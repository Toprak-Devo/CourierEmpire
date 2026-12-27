# Courier Empire – Proje Rehberi

**Ortam:** Unity 6 (6000.7.0f1) • URP • C# • UGUI (`02_Game.unity`)

## Klasör Yapısı (`Assets/Scripts/`)
- `Core`, `Save`, `Economy`, `Progression`, `Regions`, `Company`, `Simulation`
- `Vehicles`, `Employees`, `Delivery`, `Warehouse`, `CarWash`, `RepairShop`
- `UI`, `World`, `Audio` (+ `Assets/Resources/Unlocks`, `Fonts`, `UI`, `Vehicles`)

## Mimari ve Kod Kuralları
- Tüm C# scriptleri SOLID prensiplerine uygun, tek sorumluluklu ve maksimum 150-200 satır olmalıdır. Dev "Manager" sınıfları oluşturma.
- Veri yapıları için `ScriptableObject`, sistemler arası haberleşme için `C# Events / Actions` veya `Interface` kullan.
- `Update()` içinde `GetComponent()`, `Camera.main`, `FindObjectOfType()` ve `LINQ` kullanma.
- `UnityEngine.Object` üzerinde `??` operatörü ve `JsonUtility` içinde `Dictionary` kullanma.
- Yeni bir temel sistem, Event veya Interface ekledikçe aşağıdaki "Aktif Çekirdek Yapılar" bölümünü tek satırla güncelle.

## Aktif Çekirdek Yapılar
- `UnlockService` / `IUnlockCondition` / `UnlockDefinitionSO` / `UnlockStatePOCO`: Veri odaklı kilit sistemi (`OnFeatureUnlocked`, `OnUnlockProgressChanged`).
- `UnlockFeedbackUI` / `UnlockLockedPopupUI`: Kilitli silüet+"?", koşul ilerleme popup'ı, sonraki hedef ve açılış kutlaması.
- `PlayerLevelSystem` / `UnlockManager` / `LoginStreakManager`: Oyuncu seviye, XP, unvan, özellik kilit köprüsü ve 7 günlük giriş serisi.
- `EconomyManager` / `OfflineManager`: Bakiye, gelir çarpanı ve çevrimdışı kazanç.
- `FleetManager` / `DriverManager` / `DeliveryManager`: Filo, şoför atama ve teslimat akışı.
- `WarehouseManager` / `FuelStationManager` / `FuelStationPanelUI` / `BuildingVisualStageController` / `BuildingConstructionManager` / `ConstructionSitePlot` / `BuildingConstructionFX`: 6 binada seviye bazlı 3D geçiş, benzinlik paneli, harabe inşaat etkileşimi ve toz+bounce efektleri.
- `CompanySimulationManager` / `RetentionAndEventsManager` / `RegionQuestManager`: İtibar, memnuniyet, sözleşme ve günlük/haftalık görevler.
- `SaveManager`: JSON kayıt/yükleme (v4).
- `AuthManager` / `IAuthService` / `LocalFallbackAuthService` / `FirebaseAuthService` / `AuthModalUI`: Kayıt/Giriş ve misafir hesap bağlama (`OnAuthStateChanged`, Firebase SDK için `FIREBASE_AUTH_ENABLED`).
- `FirebaseBootstrapper` / `PlayerIdentityService` / `PlayerProfileService` / `PlayerDataService` / `PlayerEconomyService` / `PlayerInventoryService` / `PlayerRewardService` / `PlayerRegistrationService`: 15 haneli `M`-önekli değişmez Player ID, otomatik kullanıcı adı, Firestore/Functions mimarisi (`firebase.json`, `firestore.rules`, `functions/`).
- `LivingWorldEnvironmentService` / `DecorAndCosmeticService` / `LivingWorldConfigSO`: Gün-gece, hava durumu, mobil partikül bütçesi, grid dekor ve kozmetik sink (`OnWeatherChanged`, `OnDecorOrCosmeticChanged`).
- `StaffRosterService` / `StaffRosterConfigSO` / `StaffRosterStatePOCO`: Filo, Yıkama ve Atölye ortak personel kartları, merge ve özellik sorguları (`OnRosterChanged`, `OnStaffMerged`).
- `ClientContractService` / `CorporateContractManager` / `CorporateContractUI` / `ClientContractConfigSO` / `ClientContractStatePOCO`: Müşteri ilişkileri, 3 kademeli sözleşmeler ve 10 araç/7 gün B2B kurumsal ilanlar (`OnContractsChanged`, `OnContractResolved`, `OnClientRelationshipLevelUp`).
- `ResearchService` / `ResearchConfigSO` / `ResearchStatePOCO`: Atölye merkezli Hız/Kalite/Hacim Ar-Ge ağacı, dal-dışlama ve ücretli sıfırlama (`OnResearchCompleted`, `OnResearchReset`).
- `DispatchService` / `DispatchConfigSO` / `DispatchStatePOCO`: Süreli acil sevkiyat, manuel eşleşme bonusu ve araştırma destekli oto-atama (`OnDispatchOrdersChanged`, `OnDispatchResolved`).
- `EconomyDepthService` / `EconomyDepthConfigSO` / `ICurrencyWalletHook`: Yedek parça tedarik zinciri, yakıt dalgalanması ve saatlik denge debug raporu (`OnSparePartsChanged`).
- `LeagueAndCollectionService` / `LeaderboardManager` / `LeaderboardUI` / `IPlatformSocialService`: Sunucusuz haftalık AI lig, şehir sıralaması, başarım ve koleksiyon albümü (`OnLeagueUpdated`, `OnLeaderboardChanged`).
- `FranchiseService` / `FranchiseConfigSO` / `FranchiseStatePOCO`: Prestige / Marka Puanı, çoklu şehir kuralları ve mini hikâye diyalogları (`OnPrestigeTriggered`).
- `ModernUIKit` / `TopBarModernizer` / `WarningPopupUI` / `UIThemeConfig` / `UIManager`: Ortak UGUI bileşenleri, modern üst bar, uyarı pop-up'ı, Inter font sistemi ve ekran yönetimi.
