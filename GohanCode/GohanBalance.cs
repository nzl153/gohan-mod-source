namespace GohanMod.GohanCode;

public static class GohanBalance
{
    // 角色牌：费用、基础效果、成长系数和升级增量。

    // 初始牌
    public const int StrikeCost = 1;
    public const int StrikeDamage = 6;
    public const int StrikeUpgradeDamageBonus = 3;

    public const int DefendCost = 1;
    public const int DefendBlock = 5;
    public const int DefendUpgradeBlockBonus = 3;

    public const int AngerCost = 0;
    public const int AngerPotentialGain = 1;
    public const int AngerUpgradePotentialBonus = 1;

    public const int SonOfGokuCost = 1;
    public const int SonOfGokuTimidBlock = 6;
    public const int SonOfGokuTimidBlockUpgrade = 1;
    public const int SonOfGokuTimidWeak = 1;
    public const int SonOfGokuTimidWeakUpgrade = 1;
    public const int SonOfGokuAwakenedDamage = 8;
    public const int SonOfGokuAwakenedDamageUpgrade = 2;
    public const int SonOfGokuAwakenedVulnerable = 1;
    public const int SonOfGokuAwakenedVulnerableUpgrade = 1;

    // 普通卡
    // 放下包袱
    public const int LetGoCost = 0;
    public const int LetGoPotentialCost = 1;
    public const int LetGoExhaustCount = 1;
    public const int LetGoUpgradeMaxExhaustCount = 2;

    // 遍体鳞伤
    public const int BatteredCost = 0;
    public const int BatteredHpLoss = 3;
    public const int BatteredUpgradeHpLossDelta = -1;
    public const int BatteredPotentialGain = 2;

    // 琪琪的叮嘱
    public const int ChiChisNaggingCost = 1;
    public const int ChiChisNaggingPotentialCost = 1;
    public const int ChiChisNaggingBlock = 5;
    public const int ChiChisNaggingUpgradeBlockBonus = 2;
    public const int ChiChisNaggingDraw = 2;
    public const int ChiChisNaggingUpgradeDrawBonus = 1;

    // 深呼吸
    public const int DeepBreathCost = 0;
    public const int DeepBreathPotentialCost = 1;
    public const int DeepBreathBlock = 5;
    public const int DeepBreathUpgradeBlockBonus = 3;

    // 颤抖的拳头
    public const int TremblingFistCost = 1;
    public const int TremblingFistUpgradeCost = 0;
    public const int TremblingFistTimidDraw = 1;
    public const int TremblingFistTimidExhaust = 1;
    public const int TremblingFistAwakenedDamage = 6;
    public const int TremblingFistAwakenedBlock = 6;

    // 小小的冲撞
    public const int SmallChargeCost = 1;
    public const int SmallChargeTimidDamage = 7;
    public const int SmallChargeTimidDamageUpgrade = 3;
    public const int SmallChargeTimidDraw = 1;
    public const int SmallChargeAwakenedDamage = 14;
    public const int SmallChargeAwakenedDamageUpgrade = 4;
    public const int SmallChargeAwakenedHpLoss = 2;

    // 连续踢
    public const int RapidKicksCost = 1;
    public const int RapidKicksDamage = 3;
    public const int RapidKicksUpgradeDamageBonus = 1;
    public const int RapidKicksHits = 3;

    // 横扫
    public const int SweepingStrikeCost = 2;
    public const int SweepingStrikeTimidDamage = 10;
    public const int SweepingStrikeTimidDamageUpgrade = 4;
    public const int SweepingStrikeTimidWeak = 1;
    public const int SweepingStrikeAwakenedDamage = 12;
    public const int SweepingStrikeAwakenedDamageUpgrade = 4;
    public const int SweepingStrikeAwakenedVulnerable = 2;

    // 比克叔叔救命
    public const int SaveMePiccoloCost = 1;
    public const int SaveMePiccoloBlock = 8;
    public const int SaveMePiccoloUpgradeBlockBonus = 3;
    public const int SaveMePiccoloNextEnergy = 1;

    // 舞空术
    public const int BukujutsuCost = 1;
    public const int BukujutsuTimidBlock = 5;
    public const int BukujutsuTimidBlockUpgrade = 3;
    public const int BukujutsuTimidDraw = 1;
    public const int BukujutsuAwakenedDraw = 2;
    public const int BukujutsuAwakenedNextAttackBonus = 2;
    public const int BukujutsuAwakenedNextAttackUpgrade = 1;

    // 犹豫
    public const int HesitationCost = 0;
    public const int HesitationEnergy = 1;
    public const int HesitationDraw = 1;
    public const int HesitationUpgradeDrawBonus = 1;
    public const int HesitationFearCount = 1;

    // 计算弹道
    public const int CalculateTrajectoryCost = 1;
    public const int CalculateTrajectoryTimidCounter = 4;
    public const int CalculateTrajectoryTimidCounterUpgrade = 2;
    // 反击的学识加成单独按 ÷4（硬扛、学术论证仍 ÷3）
    public const int CalculateTrajectoryStudyDivisor = 4;
    public const int CalculateTrajectoryAwakenedDamage = 12;
    public const int CalculateTrajectoryAwakenedDamageUpgrade = 3;

    // 写作业
    public const int DoHomeworkCost = 1;
    public const int DoHomeworkTimidDraw = 2;
    public const int DoHomeworkTimidDrawUpgrade = 1;
    public const int DoHomeworkStudyThreshold = 10;
    public const int DoHomeworkBonusDraw = 1;
    public const int DoHomeworkAwakenedExhaustCount = 1;
    public const int DoHomeworkAwakenedTempStrength = 2;
    public const int DoHomeworkAwakenedTempStrengthUpgrade = 1;
    public const int DoHomeworkTrainDivisor = 8;

    // 气功波
    public const int KiBlastCost = 1;
    public const int KiBlastTimidVulnerable = 2;
    public const int KiBlastTimidVulnerableUpgrade = 1;
    public const int KiBlastTimidDraw = 1;
    public const int KiBlastDamage = 13;
    public const int KiBlastUpgradeDamageBonus = 4;
    public const int KiBlastFallBackDraw = 2;

    // 捡石头
    public const int PickUpRockCost = 0;
    public const int PickUpRockDamage = 6;
    public const int PickUpRockUpgradeDamageBonus = 3;
    public const int PickUpRockDiscard = 1;
    public const int PickUpRockWeak = 2;

    // 正拳
    public const int StraightPunchCost = 1;
    public const int StraightPunchDamage = 11;
    public const decimal StraightPunchDamagePerTrainBonus = 1m;
    public const int StraightPunchUpgradeDamageBonus = 3;
    public const int StraightPunchFearCount = 1;

    // 硬扛
    public const int EndureCost = 1;
    public const int EndureTimidDraw = 2;
    public const int EndureTimidDrawUpgrade = 1;
    public const int EndureTimidNextBlock = 3;
    public const int EndureAwakenedBlock = 8;
    public const int EndureAwakenedBlockUpgrade = 3;

    // 被逼急了
    public const int CorneredCost = 2;
    public const int CorneredDamage = 12;
    public const int CorneredUpgradeDamageBonus = 4;
    public const int CorneredDamagePerHpLoss = 4;
    public const int CorneredUpgradeDamagePerHpLossBonus = 1;
    public const int CorneredPotentialGain = 1;

    // 稳住阵脚
    public const int HoldGroundCost = 2;
    public const int HoldGroundBlock = 14;
    public const int HoldGroundUpgradeBlockBonus = 4;
    public const int HoldGroundFearCount = 1;

    // 怕得发抖
    public const int ShakingWithFearCost = 1;
    public const int ShakingWithFearBlock = 7;
    public const int ShakingWithFearUpgradeBlockBonus = 3;
    public const int ShakingWithFearBlockPerFear = 3;
    public const int ShakingWithFearUpgradeBlockPerFearBonus = 1;

    // 罕见卡
    // 比克的教导
    public const int PiccolosTeachingCost = 2;
    public const int PiccolosTeachingUpgradeCost = 1;
    public const int PiccolosTeachingBonusPotential = 1;
    public const int PiccolosTeachingBlock = 6;

    // 全力释放
    public const int FullReleaseCost = 1;
    public const int FullReleaseUpgradeDamagePerPotential = 4;
    public const int FullReleaseDamagePerPotential = 2;

    // 筋斗云
    public const int NimbusCloudCost = 2;
    public const int NimbusCloudBlock = 6;
    public const int NimbusCloudUpgradeCost = 1;

    // 魔闪光
    public const int MasenkoCost = 2;
    public const int MasenkoTimidDamage = 11;
    public const int MasenkoTimidDamageUpgrade = 5;
    public const int MasenkoAwakenedDamage = 14;
    public const int MasenkoAwakenedDamageUpgrade = 6;
    public const int MasenkoPermanentDamageGain = 4;
    public const int MasenkoCellVulnerable = 2;

    // 守护家人
    public const int ProtectFamilyCost = 1;
    public const int ProtectFamilyUpgradeCost = 0;

    // 气弹连射
    public const int KiBarrageCost = 1;
    public const int KiBarrageDamage = 3;
    public const int KiBarrageHits = 3;
    public const int KiBarrageUpgradeDamageBonus = 1;

    // 爆气
    public const int PowerUpCost = 1;
    public const int PowerUpTimidPotential = 1;
    public const int PowerUpTimidDraw = 1;
    public const int PowerUpTimidDrawUpgrade = 1;
    public const int PowerUpAwakenedHpLoss = 3;
    public const int PowerUpAwakenedTempStrength = 4;
    public const int PowerUpAwakenedTempStrengthUpgrade = 1;

    // 闪身
    public const int SidestepCost = 1;
    public const int SidestepUpgradeCost = 0;
    public const int SidestepBlock = 6;
    public const int SidestepBlur = 1;

    // 冷静下来
    public const int CalmDownCost = 1;
    public const int CalmDownDraw = 1;
    public const int CalmDownUpgradeDrawBonus = 1;

    // 怒吼
    public const int FuriousRoarCost = 1;
    public const int FuriousRoarTimidStrengthLoss = 3;
    public const int FuriousRoarTimidStrengthLossUpgrade = 1;
    public const int FuriousRoarAwakenedVulnerable = 2;
    public const int FuriousRoarAwakenedVulnerableUpgrade = 1;

    // 懦弱的坚持
    public const int TimidPersistenceCost = 1;
    public const int TimidPersistenceBlock = 8;
    public const int TimidPersistenceUpgradeBlockBonus = 3;
    public const int TimidPersistenceTransformCount = 1;

    // 一闪而过
    public const int FlashByCost = 1;
    public const int FlashByUpgradeCost = 0;
    public const int FlashByWeak = 2;
    public const int FlashByFearCount = 2;

    // 龟派气功
    public const int KamehamehaCost = 2;
    public const int KamehamehaDamage = 22;
    public const int KamehamehaUpgradeDamageBonus = 6;

    // 越战越勇
    public const int StrongerInBattleCost = 2;
    public const int StrongerInBattleUpgradeCost = 1;
    public const int StrongerInBattleBaseTempStrength = 6;
    public const int StrongerInBattleFearBonusTempStrength = 2;

    // 专注
    public const int FocusCost = 1;
    public const int FocusFreePlaysPerTurn = 1;

    // 修行之旅
    public const int TrainingJourneyCost = 1;
    public const int TrainingJourneyUpgradeCost = 0;
    public const int TrainingJourneyPotentialPerTurn = 1;

    // 荒野求生
    public const int WildernessSurvivalCost = 1;
    public const int WildernessSurvivalBlock = 4;
    public const decimal WildernessSurvivalBlockPerTrainBonus = 1m;
    public const int WildernessSurvivalUpgradeBlockBonus = 2;
    public const int WildernessSurvivalTriggersPerTurn = 3;

    // 图书馆
    public const int LibraryCost = 1;
    public const int LibraryUpgradeCost = 0;
    public const int LibraryDraw = 1;

    // 博士论文
    public const int DoctoralThesisCost = 2;
    public const int DoctoralThesisTimidNextEnergy = 2;
    public const int DoctoralThesisTimidNextEnergyUpgrade = 1;
    public const int DoctoralThesisTimidBaseDraw = 1;
    public const int DoctoralThesisTimidStudyDivisor = 10;
    public const int DoctoralThesisAwakenedBlock = 10;
    public const int DoctoralThesisAwakenedBlockUpgrade = 3;
    public const int DoctoralThesisPermanentBlockGain = 2;
    public const int DoctoralThesisPermanentBlockGainUpgrade = 1;

    // 气的感知
    public const int SenseKiPickCount = 2;
    public const int SenseKiCost = 1;
    public const int SenseKiLookCount = 5;
    public const int SenseKiUpgradeLookBonus = 2;

    // 课堂笔记
    public const int ClassNotesCost = 1;
    public const int ClassNotesUpgradeCost = 0;
    public const int ClassNotesPick = 1;

    // 一气呵成
    public const int InOneBreathCost = 2;
    public const int InOneBreathUpgradeCost = 1;
    public const int InOneBreathCardThreshold = 4;
    public const int InOneBreathDraw = 2;

    // 学术论证
    public const int AcademicProofCost = 2;
    public const int AcademicProofTimidDamage = 8;
    public const int AcademicProofTimidDamageUpgrade = 3;
    public const int AcademicProofTimidWeak = 2;
    public const int AcademicProofTimidWeakUpgrade = 1;
    public const int AcademicProofTimidVulnerable = 2;
    public const int AcademicProofTimidVulnerableUpgrade = 1;
    public const int AcademicProofAwakenedDamage = 18;
    public const int AcademicProofAwakenedDamageUpgrade = 4;
    public const int AcademicProofAwakenedFatalMaxHp = 2;

    // 登场姿势
    public const int EntrancePoseCost = 1;
    public const int EntrancePoseDuplicationStacks = 1;

    // 伟大的赛亚人
    public const int GreatSaiyamanCost = 2;
    public const int GreatSaiyamanAmount = 5;
    public const int GreatSaiyamanUpgradeAmountBonus = 2;

    // 化恐惧为勇气
    public const int FearToFuryCost = 1;
    public const int FearToFuryTransformPerTurn = 1;

    // 强撑 / 乱发气弹 / 勇往直前
    public const int HoldOnCost = 1;
    public const int HoldOnHeal = 6;
    public const int HoldOnUpgradeHealBonus = 3;
    public const int HoldOnFearCount = 2;

    public const int PanicBlastCost = 1;
    public const int PanicBlastDamage = 9;
    public const int PanicBlastUpgradeDamageBonus = 3;
    public const int PanicBlastFearCount = 1;

    public const int BraveChargeCost = 1;
    public const int BraveChargeDamage = 8;
    public const int BraveChargeUpgradeDamageBonus = 2;
    public const int BraveChargeDamagePerCourage = 4;
    public const int BraveChargeUpgradePerCourageBonus = 1;

    // 转换心情
    public const int ChangeOfHeartCost = 0;
    public const int ChangeOfHeartPotentialDelta = 2;
    public const int ChangeOfHeartDraw = 1;
    public const int ChangeOfHeartUpgradeDrawBonus = 1;

    // 休养生息
    public const int RestAndRecoverCost = 0;
    public const int RestAndRecoverEnergy = 1;
    public const int RestAndRecoverDraw = 1;
    public const int RestAndRecoverUpgradeDrawBonus = 1;

    // 放开我爸爸
    public const int LeaveMyDadAloneCost = 1;
    public const int LeaveMyDadAloneDamage = 15;
    public const int LeaveMyDadAloneUpgradeDamageBonus = 3;
    public const int LeaveMyDadAloneHpLoss = 3;
    public const int LeaveMyDadAlonePotentialGain = 2;

    // 大猿的血脉
    public const int GreatApeBloodCost = 1;
    public const int GreatApeBloodNamekPotential = 2;
    public const int GreatApeBloodLaterPotential = 1;
    public const int GreatApeBloodUpgradePotentialBonus = 1;
    public const int GreatApeBloodLaterTempStrength = 3;
    public const int GreatApeBloodUpgradeStrengthBonus = 1;

    // 舍身相护
    public const int ShieldAllyCost = 2;
    public const int ShieldAllyBlock = 20;
    public const int ShieldAllyUpgradeBlockBonus = 6;
    public const int ShieldAllyPotentialGain = 1;

    // 下定决心
    public const int MakeUpMindCost = 1;
    public const int MakeUpMindDraw = 2;

    // 一起上吧
    public const int TogetherNowCost = 1;
    public const int TogetherNowBlock = 6;
    public const int TogetherNowUpgradeBlockBonus = 3;
    public const int TogetherNowTempStrength = 2;
    public const int TogetherNowUpgradeTempStrengthBonus = 1;

    // 全神贯注 / 守护朋友 / Z 战士集合
    public const int FullConcentrationCost = 1;
    public const int FullConcentrationTimidBlock = 9;
    public const int FullConcentrationTimidBlockUpgrade = 3;
    public const int FullConcentrationTimidDraw = 2;
    public const int FullConcentrationTimidDrawUpgrade = 1;
    public const int FullConcentrationAwakenedExhaustCount = 1;
    public const int FullConcentrationEnergy = 1;
    public const int FullConcentrationUpgradeDraw = 1;
    public const int ProtectMyFriendsCost = 1;
    public const int ProtectMyFriendsUpgradeCost = 0;
    public const int ProtectMyFriendsPotential = 1;
    public const int ProtectMyFriendsPerTurnLimit = 2;
    public const int ZFightersAssembleCost = 2;
    public const int ZFightersAssembleUpgradeCost = 1;
    public const int ZFightersAssembleDraw = 2;
    public const int ZFightersAssembleEnergy = 1;
    public const int ZFightersAssemblePotentialPerAlly = 1;

    // 稀有卡
    // 隐藏的力量
    public const int HiddenPowerCost = 1;
    public const int HiddenPowerDamage = 1;
    public const int HiddenPowerBaseHits = 2;
    public const int HiddenPowerHitsPerPotential = 1;
    public const int HiddenPowerUpgradeBaseHitsBonus = 1;

    // 琪琪的饭
    public const int QiqiMealCost = 3;
    public const int QiqiMealRegen = 6;

    // 再见，鸟山明
    public const int GoodbyeToriyamaCost = 0;
    public const int GoodbyeToriyamaIntangible = 1;

    // 未来反转
    public const int FutureReversalCost = 1;
    public const int FutureReversalBlock = 8;
    public const int FutureReversalUpgradeBlockBonus = 4;
    public const int FutureReversalDraw = 1;

    // 父子龟派气功（双态牌）
    public const int FatherSonKamehamehaCost = 3;
    public const int FatherSonKamehamehaUpgradeCost = 2;
    public const int FatherSonKamehamehaTimidPotential = 4;
    public const int FatherSonKamehamehaDamage = 35;

    // 16号的遗言
    public const int SixteensLastWordsCost = 0;
    public const int SixteensLastWordsCellPotential = 10;
    public const int SixteensLastWordsOtherPotential = 5;

    // 最长老的潜力解放
    public const int GurusAwakeningCost = 3;
    public const int GurusAwakeningUpgradeCost = 2;
    public const int GurusAwakeningPotentialPerTurn = 1;
    public const int GurusAwakeningDrawPerTurn = 1;

    // 被激怒的潜力
    public const int EnragedPotentialCost = 1;
    public const int EnragedPotentialPerHpLoss = 1;

    // 直面内心
    public const int FaceWithinCost = 2;
    public const int FaceWithinUpgradeCost = 1;
    public const int FaceWithinDrawPerCourage = 1;
    public const int FaceWithinBlockPerCourage = 3;

    // 不屈
    public const int UnyieldingCost = 2;
    public const int UnyieldingStrengthPerTurn = 1;
    public const int UnyieldingHpLossPerTurn = 2;
    public const int UnyieldingPotentialPerTurn = 1;

    // 魔贯光杀炮
    public const int SpecialBeamCannonCost = 2;
    public const int SpecialBeamCannonDamage = 24;
    public const decimal SpecialBeamCannonDamagePerTrainBonus = 1m;
    public const int SpecialBeamCannonUpgradeDamageBonus = 8;
    public const int SpecialBeamCannonDamagePerHit = 5;
    public const int SpecialBeamCannonStrengthMultiplier = 2;

    // 学以致用
    public const int ApplyKnowledgeCost = 1;
    public const int ApplyKnowledgeBlock = 2;
    public const int ApplyKnowledgeUpgradeBlockBonus = 1;

    // 学者的眼镜
    public const int ScholarsGlassesCost = 2;
    public const int ScholarsGlassesUpgradeCost = 1;
    public const int ScholarsGlassesDrawPerTurn = 1;
    public const int ScholarsGlassesStudyThreshold = 15;
    public const int ScholarsGlassesEnergyBonus = 1;

    // 正义的伙伴
    public const int AllyOfJusticeCost = 2;
    public const int AllyOfJusticeUpgradeCost = 1;
    public const int AllyOfJusticeDraw = 2;
    public const int AllyOfJusticeEnergy = 1;
    public const int AllyOfJusticePerTurnLimit = 3;

    // 双面人生
    public const int DoubleLifeCost = 1;

    // 守护地球（联机限定）
    public const int ProtectEarthCost = 2;
    public const int ProtectEarthBlock = 16;
    public const int ProtectEarthUpgradeBlockBonus = 6;

    // 直面恐惧
    public const int FaceYourFearCost = 1;
    public const int FaceYourFearUpgradeCost = 0;

    // 爆裂魔闪光
    public const int BurstMasenkoCost = 3;
    public const int BurstMasenkoTimidDamage = 20;
    public const int BurstMasenkoTimidDamageUpgrade = 6;
    public const int BurstMasenkoTimidFearCount = 1;

    // 恐惧的尽头
    public const int EndOfFearCost = 2;
    public const int EndOfFearDamagePerFear = 7;
    public const int EndOfFearUpgradePerFearBonus = 2;

    // 满分答卷
    public const int PerfectScoreCost = 1;
    public const int PerfectScoreWeak = 2;
    public const int PerfectScoreUpgradeWeakBonus = 1;
    public const int PerfectScoreStudyPerKill = 1;

    // 悟饭的笔记本
    public const int NotebookCost = 2;
    public const int NotebookUpgradeCost = 1;
    public const int NotebookExtraPlaysPerTurn = 1;

    // 极限修行
    public const int ExtremeTrainingCost = 3;
    public const int ExtremeTrainingUpgradeCost = 2;
    public const int ExtremeTrainingEndTurnPotentialLoss = 3;

    // 战斗本能
    public const int BattleInstinctCost = 2;
    public const int BattleInstinctBaseDamage = 14;
    public const int BattleInstinctStrengthMultiplier = 5;
    public const int BattleInstinctUpgradeMultiplierBonus = 2;

    // 伟大的赛亚人参上
    public const int GreatSaiyamanArrivesCost = 0;
    public const int GreatSaiyamanArrivesDraw = 2;
    public const int GreatSaiyamanArrivesUpgradeDrawBonus = 1;

    // 沙鲁游戏
    public const int CellGamesCost = 0;
    public const int CellGamesPotentialGain = 1;
    public const int CellGamesUpgradePotentialBonus = 1;

    // 悟空的信任
    public const int GokusTrustCost = 1;
    public const int GokusTrustBurstThreshold = 8;

    // 先古牌
    // 绝对不饶恕你（替换初始牌「愤怒」）
    public const int NeverForgiveCost = 0;
    public const int NeverForgivePotentialGain = 4;
    public const int NeverForgiveUpgradePotentialBonus = 2;

    // 知识就是力量（学识派规则能力）
    public const int KnowledgeIsPowerCost = 3;
    public const int KnowledgeIsPowerUpgradeCost = 2;
    public const int KnowledgeIsPowerStudyDivisor = 4;
    public const int KnowledgeIsPowerExtraGotenAttacks = 1;

    public const int BeastTransformCost = 0;

    public const int UltimateTransformCost = 0;
    public const int UltimateTransformPotentialCost = BurstThreshold;

    // 衍生牌
    public const int AngryHeadbuttCost = 0;
    public const int AngryHeadbuttPotentialCost = 10;
    public const int AngryHeadbuttDamage = 30;
    public const int AngryHeadbuttUpgradeDamageBonus = 10;
    public const int AngryHeadbuttVulnerable = 2;

    public const int CourageCost = 0;
    public const int CourageEnergy = 1;
    public const int CouragePotential = 1;

    // 我要好好折磨你（沙鲁期超二爆发）
    public const int MakeYouSufferCost = 0;
    public const int MakeYouSufferDamage = 10;
    public const int MakeYouSufferBonusPercent = 50;
    public const int MakeYouSufferUpgradeBonusPercent = 50;

    // 你就这点实力吗
    public const int IsThatAllCost = 2;
    public const int IsThatAllDamage = 30;
    public const int IsThatAllUpgradeDamageBonus = 10;

    // 变身赛亚超人（中间态开局）
    public const int TransformSaiyamanCost = 1;
    public const int TransformSaiyamanUpgradeCost = 0;

    // 你们要对小芳干什么（锻炼线开局）
    public const int HandsOffPanCost = 0;
    public const int HandsOffPanUpgradeBonus = 1;

    // 逆流而上的眼泪
    public const int RisingTearsCost = 0;
    public const int RisingTearsHealPercent = 10;
    public const int RisingTearsStrength = 2;
    public const int RisingTearsDexterity = 1;
    public const int RisingTearsUpgradeStrengthBonus = 1;
    public const int RisingTearsUpgradeDexterityBonus = 1;

    // 终极魔贯光杀炮（野兽饭变身；常量沿用旧名）
    public const int UltimateMasenkoCost = 3;
    public const int UltimateMasenkoDamage = 100;
    public const int UltimateMasenkoUpgradeDamageBonus = 20;

    public const int GotenAttackCost = 0;

    public const int SummonGotenCost = 0;

    // 能力：潜力、形态加成、随从和战斗内触发的效果。

    // 潜力与觉醒（娜美克星阶段）
    public const int AwakenThreshold = 4;
    public const int BurstThreshold = 10;
    public const int AwakenedPlayPotentialCost = 1;
    public const int PotentialOnFirstHpLossPerTurn = 1;
    public const int NamekBurstStrength = 2;
    public const int NamekBurstDexterity = 2;

    // 成年路线常驻数值
    public const int ScholarCostReduction = 1;
    public const int ScholarWeakPerTurn = 1;
    public const int FighterStartStrength = 1;
    public const int FighterStartDexterity = 1;
    public const int FighterPotentialPerTurn = 1;

    // 觉醒与高阶形态
    public const int NamekAwakenStrength = 1;
    public const int NamekAwakenDexterity = 1;
    public const int SuperSaiyan1Strength = 2;
    public const int SuperSaiyan1Dexterity = 1;
    public const int BalancedAwakenStrength = 3;
    public const int BalancedAwakenDexterity = 1;
    public const int FighterSuperSaiyan2Strength = 3;
    public const int FighterSuperSaiyan2Dexterity = 1;
    public const int ScholarAwakenStrength = 2;
    public const int ScholarAwakenDexterity = 1;

    public const int CellSuperSaiyan2Strength = 5;
    public const int CellSuperSaiyan2Dexterity = 3;

    public const int UltimateStrength = 6;
    public const int UltimateDexterity = 3;
    public const int UltimateMaxEnergyBonus = 1;
    public const int UltimateExtraDrawPerTurn = 1;

    public const int BeastRageThreshold = 30;
    public const int BeastStrength = 8;
    public const int BeastDexterity = 6;
    public const int BeastExhaustBonusStrengthPerCard = 1;
    public const int BeastExhaustBonusDexterityPerCard = 1;
    public const int BeastMaxEnergyBonus = 1;
    public const int BeastExtraDrawPerTurn = 2;

    // 沙鲁期专属：悲愤
    public const int GriefSelfHitGain = 1;
    public const int GriefAllyFirstHitGain = 1;
    public const int GriefAllyDeathGain = 6;
    public const int GriefTearThreshold = 6;

    // 赛亚超人服装
    public const int SaiyamanSuitStrength = 1;
    public const int SaiyamanSuitDexterity = 1;
    public const int SaiyamanSuitBreakDamageThreshold = 10;

    // 野比饭专属：悟天
    public const int GotenBaseHp = 15;
    // 悟天生命 = 基础 + 学识×3/4（向下取整）
    public const int GotenHpStudyNumerator = 3;
    public const int GotenHpStudyDenominator = 4;
    public const int GotenSuperSaiyanStudyThreshold = 25;
    public const int GotenAttackBaseDamage = 5;
    public const int GotenAttackStudyDivisor = 2;
    public const int GotenSuperSaiyanAttackMultiplier = 2;
    public const int GotenDeathRageGain = 5;

    // 卡牌附带能力
    public const int NotebookExtraPlaysPerTrigger = 1;
    public const int GotenAttackCardsPerTurn = 1;

    // 遗物：四星球帽子 / 四星球（奥罗巴斯升级版）
    public const int FourStarHatStartingPotential = 2;
    public const int FourStarBallStartingPotential = 3;
    public const int FourStarBallPotentialPerTurn = 1;

    // 成长：初始生命、战后成长、路线和战斗外奖励。

    public const int StartingHp = 70;
    public const int GrowUpMaxHpGain = 5;
    public const int EliteGrowthProgress = 1;
    public const int BossGrowthProgress = 2;
    public const int GrowthProgressPerStage = 2;
    public const int RouteDiffThreshold = 5;
    public const int StudyPerMaxEnergy = 12;
    public const int StudyGainPerChoice = 1;
    public const int TrainGainPerChoice = 1;
    public const int TrainMaxHpGain = 1;
    public const int StudyScalingDivisor = 3;
    public const int TrainScalingDivisor = 5;

    // 战后成长的随机临时收益：只作用于下一场战斗，学习、锻炼各四种。
    public const int GrowthBonusPrepEnergy = 1;
    public const int GrowthBonusReadingDraw = 2;
    public const int GrowthBonusInsightEnergy = 1;
    public const int GrowthBonusInsightDraw = 1;
    public const int GrowthBonusSolveMinCost = 2;
    public const int GrowthBonusSolveCostReduction = 1;
    public const int GrowthBonusSolveDraw = 1;
    public const int GrowthBonusStrength = 1;
    public const int GrowthBonusDexterity = 1;
    public const int GrowthBonusBlock = 8;
    public const int GrowthBonusPotential = 1;

    // 事件、遗物与药水
    public const int WildernessHpLoss = 8;
    public const int WildernessTrainGain = 2;
    public const int WildernessStudyGain = 2;
    public const int WildernessCapeMaxHpLoss = 4;
    public const int HighSchoolStudyGain = 1;
    public const int HighSchoolHeal = 15;
    public const int HighSchoolCafeteriaGold = 40;
    public const int ElderKaiMaxHpLossPercent = 15;
    public const int ElderKaiPotentialPerCombat = 1;
    public const int ElderKaiSwordHpLoss = 10;
    public const int ElderKaiWatchHeal = 15;
    public const int PiccoloCapeBlock = 4;
    public const int SaiyamanWatchDraw = 2;
    public const int ChiChiBentoHeal = 10;
    public const int OldKaiBlessingPotential = 3;
    public const int WildernessUpgradeCount = 1;
    public const int ChiChiBentoGrowthGain = 1;

    // 未来悟饭：时光机、决意、阶段门槛和衍生牌。
    // 事件「时光机」
    public const int TimeMachineEventMaxHpLoss = 10;
    public const int TimeMachineEventHeal = 10;

    // 三个阶段共用额外抽牌数，变身时不叠加。
    public const int FutureResolvePerHpLoss = 1;
    public const int FutureExtraDrawPerTurn = 1;

    public const int FutureBaseStrength = 1;
    public const int FutureBaseDexterity = -1;

    public const int FutureSuperSaiyanResolveThreshold = 6;
    public const int FutureSuperSaiyanStrength = 4;
    public const int FutureSuperSaiyanDexterity = 2;

    public const int FutureLastHopeResolveThreshold = 15;
    public const int FutureLastHopeStrength = 8;
    public const int FutureLastHopeDexterity = 3;
    public const int FutureLastHopeVigorPerTurn = 6;

    // 未来悟饭体系卡
    public const int FutureAwakeningCost = 0;
    public const int FutureLastHopeCost = 0;

    // 雨中奋战
    public const int FutureFightInRainCost = 1;
    public const int FutureFightInRainDamage = 8;
    public const int FutureFightInRainUpgradeDamageBonus = 3;
    public const int FutureFightInRainResolveGain = 1;

    // 训练特兰克斯
    public const int FutureTrainTrunksCost = 1;
    public const int FutureTrainTrunksDraw = 2;
    public const int FutureTrainTrunksUpgradeDrawBonus = 1;
    public const int FutureTrainTrunksNextEnergy = 1;

    // 掩护撤退
    public const int FutureCoverRetreatCost = 1;
    public const int FutureCoverRetreatBlock = 10;
    public const int FutureCoverRetreatUpgradeBlockBonus = 3;
    public const int FutureCoverRetreatResolveGain = 1;

    // 还不能倒下
    public const int FutureCannotFallYetCost = 1;
    public const int FutureCannotFallYetUpgradeCost = 0;
    public const int FutureCannotFallYetSurviveHp = 1;

    // 独臂魔闪光
    public const int FutureOneArmMasenkoCost = 2;
    public const int FutureOneArmMasenkoBaseDamage = 10;
    public const int FutureOneArmMasenkoUpgradeDamageBonus = 4;
    public const int FutureOneArmMasenkoDamagePerResolve = 1;

    // 希望，交给你了
    public const int FutureHopeToYouCost = 2;
    public const int FutureHopeToYouBaseDamage = 30;
    public const int FutureHopeToYouUpgradeDamageBonus = 10;
    public const int FutureHopeToYouDamagePerResolve = 2;

    // 敌人：精英的基础值、进阶值和专属战利品。

    // 栽培人
    public const int SaibamanHp = 33;
    public const int SaibamanHpAscension = 35;
    public const int SaibamanClaw = 7;
    public const int SaibamanClawAscension = 8;
    public const int SaibamanAcid = 5;
    public const int SaibamanAcidAscension = 6;
    public const int SaibamanAcidWeak = 1;
    public const int SaibamanExplode = 17;
    public const int SaibamanExplodeAscension = 19;
    public const int SaibamanGrabFear = 1;
    public const int SaibamanGrabKakarotStrength = 1;

    // 遗物「栽培人的种子」：打赢栽培人精英额外掉落
    public const int SaibamanSeedTurn = 3;
    public const int SaibamanSeedDamage = 12;

    // 精英「达普拉」
    public const int DaburaHp = 345;
    public const int DaburaHpAscension = 368;
    public const int DaburaSpit = 12;
    public const int DaburaSpitAscension = 14;
    public const int DaburaSword = 32;
    public const int DaburaSwordAscension = 39;
    public const int DaburaPower = 14;
    public const int DaburaPowerAscension = 16;
    public const int DaburaStrength = 3;
    public const int DaburaStrengthAscension = 4;
    public const int DaburaFlame = 8;
    public const int DaburaFlameAscension = 9;
    public const int DaburaFlameBaseHits = 3;
    public const int DaburaPetrificationStacks = 1;
    // 达普拉自己的第 1、2、4 回合各吐一口：玩家第 2 回合起依次石化 1/2/2/3 张后封顶，石化的牌本回合不能打出
    public const int DaburaPetrificationMaxStacks = 3;

    // 精英「小沙鲁」
    public const int CellJrHp = 55;
    public const int CellJrHpAscension = 60;
    public const int CellJrKick = 5;
    public const int CellJrKickAscension = 6;
    public const int CellJrKickHits = 2;
    public const int CellJrBlast = 12;
    public const int CellJrBlastAscension = 14;
    public const int CellJrBrotherhoodStrength = 1;
    public const int CellJrBrotherhoodStrengthAscension = 2;
    public const int CellJrMimicKickHits = 3;
    public const int CellJrMimicGuardBlock = 8;

    // 敌人：第四幕 Boss 的奖励、联机缩放与战斗数值。
    public const int ActFourBossGoldAscension = 75;
    public const int ActFourBossGold = 100;
    public const decimal ActFourMultiplayerScaling = 1.3m;
    public const int ActFourBossCardChoices = 3;
    public const int BossRushEnterHealPercent = 40;

    // 第四幕 Boss「魔人布欧」（胖布欧 → 超级布欧）
    public const int FatBuuHp = 345;
    public const int FatBuuHpAscension = 368;
    public const int FatBuuBelly = 23;
    public const int FatBuuBellyAscension = 28;
    public const int FatBuuFlurry = 8;
    public const int FatBuuFlurryAscension = 9;
    public const int FatBuuFlurryHits = 5;
    public const int FatBuuAngry = 12;
    public const int FatBuuAngryAscension = 14;
    public const int FatBuuAngryStrength = 3;
    public const int FatBuuAngryStrengthAscension = 4;

    public const int SuperBuuHp = 530;
    public const int SuperBuuHpAscension = 565;
    public const int SuperBuuBlast = 9;
    public const int SuperBuuBlastAscension = 10;
    public const int SuperBuuBlastHits = 4;
    public const int SuperBuuAbsorb = 21;
    public const int SuperBuuAbsorbAscension = 25;
    public const int SuperBuuKamehameha = 28;
    public const int SuperBuuKamehamehaAscension = 32;
    public const int BuuAttackFollowUpBlock = 10;
    public const int BuuAllyDeathStrength = 3;
    public const int BuuAllyDeathStrengthAscension = 4;
    // 再生按血量上限百分比给（随联机血量缩放），之后照原版每回合减 1 层
    public const int FatBuuRegenPercent = 10;
    public const int SuperBuuRegenPercent = 5;
    public const int SuperBuuAbsorbMaxStrength = 5;
    public const int SuperBuuAbsorbGotenStrength = 3;

    public const int BuuSweetCost = 0;
    public const int BuuCandyEnergy = 1;
    public const int BuuChocolateDraw = 2;

    // 第四幕 Boss「沙鲁 Max」
    public const int CellMaxHp = 865;
    public const int CellMaxHpAscension = 920;
    public const int CellMaxStomp = 23;
    public const int CellMaxStompAscension = 28;
    public const int CellMaxChargeBlock = 30;
    public const int CellMaxChargeBlockLossPerInterrupt = 15;
    public const int CellMaxInterruptThreshold = 40;
    public const int CellMaxSlam = 69;
    public const int CellMaxSlamAscension = 83;
    // 打断后改为砸偏，下次蓄力提高打断门槛。
    public const int CellMaxSlamInterrupted = 29;
    public const int CellMaxSlamInterruptedAscension = 35;
    public const int CellMaxInterruptThresholdStep = 20;
    // 血量打空后照原版瀑布巨人：下回合准备，再下回合自爆；伤害取血量上限百分比，可被格挡和虚弱减免
    public const int CellMaxSelfDestructPercent = 10;
    public const int CellMaxEnrageHpDivisor = 2;
    public const int CellMaxEnrageDamageNumerator = 6;
    public const int CellMaxEnrageDamageDenominator = 5;
    public const decimal CellMaxExposedDamageMultiplier = 1.5m;
}
