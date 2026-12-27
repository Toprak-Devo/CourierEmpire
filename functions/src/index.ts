import * as admin from "firebase-admin";
import { onCall, HttpsError } from "firebase-functions/v2/https";
import * as crypto from "crypto";

admin.initializeApp();
const db = admin.firestore();

const SCHEMA_VERSION = 1;
const ID_ALPHABET = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
const PLAYER_ID_REGEX = /^M[A-Z0-9]{14}$/;
const USERNAME_REGEX = /^[A-Za-z0-9_]{4,20}$/;

function generatePublicId(): string {
  const bytes = crypto.randomBytes(14);
  let out = "M";
  for (let i = 0; i < 14; i++) {
    out += ID_ALPHABET[bytes[i] % ID_ALPHABET.length];
  }
  return out;
}

function generateAutoUsername(): string {
  const num = crypto.randomInt(10000000, 99999999);
  return `M${num}`;
}

function normalizeUsername(raw: string): string {
  return raw.trim().toLowerCase();
}

/**
 * Idempotent profile & identity initializer.
 * Atomically allocates a globally unique 15-char M-prefixed Player ID and auto username.
 * Safe to call repeatedly after interrupted first logins.
 */
export const initializePlayerProfile = onCall(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Authentication required.");
  }

  const uid = request.auth.uid;
  const userRef = db.collection("users").doc(uid);

  const existing = await userRef.get();
  if (existing.exists && existing.data()?.publicId) {
    await userRef.update({
      lastLoginAt: admin.firestore.FieldValue.serverTimestamp(),
      lastActiveAt: admin.firestore.FieldValue.serverTimestamp(),
      updatedAt: admin.firestore.FieldValue.serverTimestamp(),
    });
    return { created: false, profile: existing.data() };
  }

  const token = request.auth.token;
  const isAnonymous = token.firebase?.sign_in_provider === "anonymous";
  const authProvider = token.firebase?.sign_in_provider || "anonymous";
  const email = token.email || "";

  let allocatedProfile: Record<string, unknown> | null = null;

  for (let attempt = 0; attempt < 12; attempt++) {
    const candidateId = generatePublicId();
    const candidateUsername = generateAutoUsername();
    const normUser = normalizeUsername(candidateUsername);

    const idRef = db.collection("playerIds").doc(candidateId);
    const unameRef = db.collection("usernames").doc(normUser);

    try {
      await db.runTransaction(async (tx) => {
        const uSnap = await tx.get(userRef);
        if (uSnap.exists && uSnap.data()?.publicId) {
          allocatedProfile = uSnap.data() || null;
          return;
        }

        const [idSnap, unSnap] = await Promise.all([tx.get(idRef), tx.get(unameRef)]);
        if (idSnap.exists || unSnap.exists) {
          throw new Error("COLLISION_RETRY");
        }

        const now = admin.firestore.FieldValue.serverTimestamp();
        const profile = {
          publicId: candidateId,
          username: candidateUsername,
          displayName: candidateUsername,
          email,
          authProvider,
          isAnonymous,
          registrationCompleted: !isAnonymous,
          accountStatus: "active",
          createdAt: now,
          updatedAt: now,
          lastLoginAt: now,
          lastActiveAt: now,
          schemaVersion: SCHEMA_VERSION,
        };

        tx.set(idRef, { uid, createdAt: now });
        tx.set(unameRef, { uid, createdAt: now });
        tx.set(userRef, profile);

        tx.set(userRef.collection("gameData").doc("profile"), {
          level: 1,
          experience: 0,
          tutorialCompleted: false,
          currentProgress: 0,
          unlockedFeatures: [],
        });

        tx.set(userRef.collection("economy").doc("wallet"), {
          coins: 0,
          gems: 0,
          otherCurrencies: {},
          updatedAt: now,
        });

        tx.set(userRef.collection("settings").doc("preferences"), {
          language: "tr",
          soundEnabled: true,
          musicEnabled: true,
          notificationsEnabled: true,
          privacySettings: { showInLeaderboard: true },
        });

        allocatedProfile = {
          ...profile,
          createdAt: new Date().toISOString(),
          updatedAt: new Date().toISOString(),
        };
      });
      break;
    } catch (err) {
      if ((err as Error).message !== "COLLISION_RETRY") throw err;
    }
  }

  if (!allocatedProfile) {
    throw new HttpsError("internal", "Could not allocate unique Player ID.");
  }
  return { created: true, profile: allocatedProfile };
});

/**
 * Syncs permanent credential linking status after anonymous -> email/password link.
 * Preserves Firebase UID, Player ID, username, and all game data.
 */
export const syncAccountRegistration = onCall(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Authentication required.");
  }

  const uid = request.auth.uid;
  const provider = request.auth.token.firebase?.sign_in_provider || "anonymous";
  const isAnonymous = provider === "anonymous";
  const email = request.auth.token.email || "";

  const userRef = db.collection("users").doc(uid);
  await userRef.update({
    authProvider: provider,
    isAnonymous,
    registrationCompleted: !isAnonymous,
    email,
    updatedAt: admin.firestore.FieldValue.serverTimestamp(),
    lastActiveAt: admin.firestore.FieldValue.serverTimestamp(),
  });

  return { success: true, registrationCompleted: !isAnonymous, email };
});

/**
 * Changes player's username ONLY after permanent registration is complete.
 * Atomically reserves new username and releases the previous reservation.
 */
export const changeUsername = onCall(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Authentication required.");
  }

  const rawUsername = String(request.data?.newUsername || "").trim();
  if (!USERNAME_REGEX.test(rawUsername)) {
    throw new HttpsError(
      "invalid-argument",
      "Username must be 4-20 alphanumeric characters or underscores."
    );
  }

  const uid = request.auth.uid;
  const normNew = normalizeUsername(rawUsername);
  const userRef = db.collection("users").doc(uid);
  const newUnameRef = db.collection("usernames").doc(normNew);

  await db.runTransaction(async (tx) => {
    const uSnap = await tx.get(userRef);
    if (!uSnap.exists) {
      throw new HttpsError("not-found", "Player profile not found.");
    }
    const uData = uSnap.data()!;
    if (uData.isAnonymous || !uData.registrationCompleted) {
      throw new HttpsError(
        "failed-precondition",
        "Please register your account to unlock username customization."
      );
    }

    const oldNorm = normalizeUsername(String(uData.username || ""));
    if (oldNorm === normNew) return;

    const newSnap = await tx.get(newUnameRef);
    if (newSnap.exists) {
      throw new HttpsError("already-exists", "Username is already taken.");
    }

    tx.set(newUnameRef, { uid, createdAt: admin.firestore.FieldValue.serverTimestamp() });
    if (oldNorm) {
      tx.delete(db.collection("usernames").doc(oldNorm));
    }
    tx.update(userRef, {
      username: rawUsername,
      displayName: rawUsername,
      updatedAt: admin.firestore.FieldValue.serverTimestamp(),
    });
  });

  return { success: true, username: rawUsername };
});

/**
 * Trusted server-side reward claim with idempotency protection.
 */
export const claimReward = onCall(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Authentication required.");
  }

  const uid = request.auth.uid;
  const rewardId = String(request.data?.rewardId || "").trim();
  const referenceId = String(request.data?.referenceId || rewardId).trim();
  if (!rewardId) {
    throw new HttpsError("invalid-argument", "rewardId is required.");
  }

  const userRef = db.collection("users").doc(uid);
  const rewardRef = userRef.collection("rewards").doc(rewardId);
  const walletRef = userRef.collection("economy").doc("wallet");
  const txRef = userRef.collection("transactions").doc(`claim_${referenceId}`);

  const result = await db.runTransaction(async (tx) => {
    const [rSnap, existingTxSnap, wSnap] = await Promise.all([
      tx.get(rewardRef),
      tx.get(txRef),
      tx.get(walletRef),
    ]);

    if (existingTxSnap.exists) {
      throw new HttpsError("already-exists", "Reward already claimed.");
    }
    if (!rSnap.exists) {
      throw new HttpsError("not-found", "Reward not found.");
    }

    const rData = rSnap.data()!;
    if (rData.claimStatus === "claimed") {
      throw new HttpsError("already-exists", "Reward already claimed.");
    }

    const amount = Number(rData.rewardAmount || 0);
    const currencyType = String(rData.rewardType || "coins");
    if (amount <= 0) {
      throw new HttpsError("failed-precondition", "Invalid reward amount.");
    }

    const now = admin.firestore.FieldValue.serverTimestamp();
    const curBalance = Number(wSnap.exists ? wSnap.data()?.[currencyType] || 0 : 0);

    tx.update(rewardRef, { claimStatus: "claimed", claimedAt: now });
    tx.set(
      walletRef,
      { [currencyType]: curBalance + amount, updatedAt: now },
      { merge: true }
    );
    tx.set(txRef, {
      transactionType: "reward_claim",
      currencyType,
      amount,
      source: rData.source || "server_reward",
      createdAt: now,
      referenceId,
    });

    return { rewardId, currencyType, amount, newBalance: curBalance + amount };
  });

  return { success: true, ...result };
});

/**
 * Admin-only: resolves a 15-char M-prefixed Garagio Player ID to Firebase UID and grants reward.
 */
export const adminGrantRewardByPlayerId = onCall(async (request) => {
  if (!request.auth || request.auth.token.admin !== true) {
    throw new HttpsError("permission-denied", "Administrator privileges required.");
  }

  const publicId = String(request.data?.publicId || "").trim().toUpperCase();
  const currencyType = String(request.data?.currencyType || "coins");
  const amount = Number(request.data?.amount || 0);
  const source = String(request.data?.source || "admin_grant");
  const referenceId = String(request.data?.referenceId || "").trim();

  if (!PLAYER_ID_REGEX.test(publicId) || amount <= 0 || !referenceId) {
    throw new HttpsError("invalid-argument", "Invalid publicId, amount, or referenceId.");
  }

  const idSnap = await db.collection("playerIds").doc(publicId).get();
  if (!idSnap.exists) {
    throw new HttpsError("not-found", "Player ID not found.");
  }

  const targetUid = String(idSnap.data()!.uid);
  const userRef = db.collection("users").doc(targetUid);
  const rewardRef = userRef.collection("rewards").doc(referenceId);

  await db.runTransaction(async (tx) => {
    const rSnap = await tx.get(rewardRef);
    if (rSnap.exists) {
      throw new HttpsError("already-exists", "Duplicate referenceId.");
    }

    const now = admin.firestore.FieldValue.serverTimestamp();
    tx.set(rewardRef, {
      rewardType: currencyType,
      rewardAmount: amount,
      claimStatus: "unclaimed",
      claimedAt: null,
      source,
      createdAt: now,
    });
    tx.set(db.collection("securityLogs").doc(), {
      action: "admin_grant_reward",
      adminUid: request.auth!.uid,
      targetUid,
      publicId,
      currencyType,
      amount,
      referenceId,
      createdAt: now,
    });
  });

  return { success: true, targetUid, publicId, rewardId: referenceId };
});
