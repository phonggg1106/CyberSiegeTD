using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using AnutoTD.Combat;
using AnutoTD.Core;
using AnutoTD.Data;
using AnutoTD.Enemies;

namespace AnutoTD.Editor
{
    public static class Stage7ContentBuilder
    {
        private const string EnemyArtFolder = "Assets/Art/Enemies";
        private const string EnemyDataFolder = "Assets/Data/Enemies";
        private const string EnemyPrefabFolder = "Assets/Prefabs/Enemies";
        private const string AnimationFolder = "Assets/Animation";
        private const string GameplayScene = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Anuto TD/Build Stage 7 Content")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            EnemyDataSO healer = CreateOrUpdateData(
                "Enemy_Healer_Data", EnemyType.Healer, "Healer", "healer.png",
                180f, 1.7f, 45, 1, false, 0f);

            EnemyDataSO saboteur = CreateOrUpdateData(
                "Enemy_Saboteur_Data", EnemyType.Saboteur, "Saboteur", "saboteur.png",
                140f, 2.6f, 50, 1, false, 0f);

            EnemyDataSO witch = CreateOrUpdateData(
                "Enemy_WitchBoss_Data", EnemyType.WitchBoss, "Witch Boss", "boss_witch.png",
                2500f, 0.75f, 500, 8, false, 5f);

            RuntimeAnimatorController healerAnimator = CreateAnimator(
                "Enemy_Healer", "healer.png", 10f);
            RuntimeAnimatorController saboteurAnimator = CreateAnimator(
                "Enemy_Saboteur", "saboteur.png", 12f);
            RuntimeAnimatorController witchAnimator = CreateAnimator(
                "Enemy_WitchBoss", "boss_witch.png", 8f);

            CreateEnemyPrefab(
                "Enemy_Healer", healer, healerAnimator, 0.52f, typeof(HealerAura));
            CreateEnemyPrefab(
                "Enemy_Saboteur", saboteur, saboteurAnimator, 0.48f, typeof(SaboteurAbility));
            CreateEnemyPrefab(
                "Enemy_WitchBoss", witch, witchAnimator, 0.9f, typeof(WitchStormAbility));

            AddAbilityToPrefab("Enemy_Boss", typeof(BossEmpAbility));
            ConfigureProjectileDamage();
            FixExistingData();
            ConfigureWaveSpawner();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("<color=green>[Stage 7]</color> Đã tạo và cấu hình toàn bộ quái Giai đoạn 7.");
        }

        private static EnemyDataSO CreateOrUpdateData(
            string assetName,
            EnemyType type,
            string displayName,
            string spriteSheet,
            float health,
            float speed,
            int reward,
            int baseDamage,
            bool flying,
            float physicalArmor)
        {
            string path = $"{EnemyDataFolder}/{assetName}.asset";
            EnemyDataSO data = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(path);

            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyDataSO>();
                AssetDatabase.CreateAsset(data, path);
            }

            data.enemyType = type;
            data.enemyName = displayName;
            data.sprite = LoadSprites($"{EnemyArtFolder}/{spriteSheet}").First();
            data.maxHealth = health;
            data.moveSpeed = speed;
            data.rewardCredits = reward;
            data.damageToBase = baseDamage;
            data.isFlying = flying;
            data.physicalArmor = physicalArmor;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static RuntimeAnimatorController CreateAnimator(
            string enemyName,
            string spriteSheet,
            float frameRate)
        {
            string clipPath = $"{AnimationFolder}/{enemyName}_Walk.anim";
            string controllerPath = $"{AnimationFolder}/{enemyName}.controller";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);

            if (clip == null)
            {
                clip = new AnimationClip
                {
                    name = $"{enemyName}_Walk",
                    frameRate = frameRate
                };

                Sprite[] frames = LoadSprites($"{EnemyArtFolder}/{spriteSheet}");
                EditorCurveBinding binding = new EditorCurveBinding
                {
                    type = typeof(SpriteRenderer),
                    path = string.Empty,
                    propertyName = "m_Sprite"
                };

                ObjectReferenceKeyframe[] keys = frames
                    .Select((sprite, index) => new ObjectReferenceKeyframe
                    {
                        time = index / frameRate,
                        value = sprite
                    })
                    .ToArray();

                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            RuntimeAnimatorController controller =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);

            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(
                    controllerPath, clip);
            }

            return controller;
        }

        private static Sprite[] LoadSprites(string assetPath)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name)
                .ToArray();

            if (sprites.Length == 0)
            {
                throw new InvalidOperationException($"Không tìm thấy sprite trong {assetPath}");
            }

            return sprites;
        }

        private static void CreateEnemyPrefab(
            string prefabName,
            EnemyDataSO data,
            RuntimeAnimatorController animatorController,
            float colliderRadius,
            Type abilityType)
        {
            string path = $"{EnemyPrefabFolder}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = data.sprite;
            renderer.sortingOrder = 5;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = colliderRadius;

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;

            EnemyController controller = root.AddComponent<EnemyController>();
            controller.rotationOffset = 90f;
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("enemyData").objectReferenceValue = data;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent(abilityType);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void AddAbilityToPrefab(string prefabName, Type abilityType)
        {
            string path = $"{EnemyPrefabFolder}/{prefabName}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            if (root.GetComponent(abilityType) == null)
            {
                root.AddComponent(abilityType);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void ConfigureProjectileDamage()
        {
            SetProjectile("CanonShot", DamageType.Physical, false);
            SetProjectile("DualCanonShot", DamageType.Physical, false);
            SetProjectile("MachineGunShot", DamageType.Physical, false);
            SetProjectile("GlueShot", DamageType.Physical, false);
            SetProjectile("GlueFocusedShot", DamageType.Physical, false);
            SetProjectile("LaserShot", DamageType.Energy, false);
            SetProjectile("StraightLaserShot", DamageType.Energy, false);
            SetProjectile("BouncingLaserShot", DamageType.Energy, false);
            SetProjectile("MortarShot", DamageType.Explosive, false);
            SetProjectile("RocketShot", DamageType.Explosive, false);
            SetProjectile("MineShot", DamageType.Explosive, true);
        }

        private static void SetProjectile(string prefabName, DamageType type, bool isMine)
        {
            string path = $"Assets/Prefabs/Projectiles/{prefabName}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Projectile projectile = root.GetComponent<Projectile>();

            if (projectile == null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                throw new InvalidOperationException($"{prefabName} không có Projectile component");
            }

            projectile.damageType = type;
            projectile.isMine = isMine;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void FixExistingData()
        {
            EnemyDataSO soldier = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(
                $"{EnemyDataFolder}/Enemy_Soldier_Data.asset");
            if (soldier != null && string.IsNullOrWhiteSpace(soldier.enemyName))
            {
                soldier.enemyName = "Soldier";
                EditorUtility.SetDirty(soldier);
            }
        }

        private static void ConfigureWaveSpawner()
        {
            var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
            WaveSpawner spawner = UnityEngine.Object.FindFirstObjectByType<WaveSpawner>();

            if (spawner == null)
            {
                throw new InvalidOperationException("SampleScene không có WaveSpawner");
            }

            (EnemyType type, string prefab, string data)[] entries =
            {
                (EnemyType.Soldier, "Enemy_Soldier", "Enemy_Soldier_Data"),
                (EnemyType.Blob, "Enemy_Blob", "Enemy_Blob_Data"),
                (EnemyType.Sprinter, "Enemy_Sprinter", "Enemy_Sprinter_Data"),
                (EnemyType.ShieldBearer, "Enemy_ShieldBearer", "Enemy_ShieldBearer_Data"),
                (EnemyType.Flyer, "Enemy_Flyer", "Enemy_Flyer_Data"),
                (EnemyType.Healer, "Enemy_Healer", "Enemy_Healer_Data"),
                (EnemyType.Saboteur, "Enemy_Saboteur", "Enemy_Saboteur_Data"),
                (EnemyType.Boss, "Enemy_Boss", "Enemy_Boss_Data"),
                (EnemyType.WitchBoss, "Enemy_WitchBoss", "Enemy_WitchBoss_Data")
            };

            SerializedObject serializedSpawner = new SerializedObject(spawner);
            SerializedProperty list = serializedSpawner.FindProperty("enemyPrefabs");
            list.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("type").enumValueIndex = (int)entries[i].type;
                item.FindPropertyRelative("prefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{EnemyPrefabFolder}/{entries[i].prefab}.prefab");
                item.FindPropertyRelative("data").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<EnemyDataSO>(
                        $"{EnemyDataFolder}/{entries[i].data}.asset");
            }

            serializedSpawner.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
