using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class LinkPlayerSprites
{
    [MenuItem("Tools/Bomberman/LinkPlayerSprites")]
    public static void Run()
    {
        string[] sheetPaths =
        {
            "Assets/Sprites/Characters/Player_Naranja.png",
            "Assets/Sprites/Characters/Player_Rojo.png",
            "Assets/Sprites/Characters/Player_Gris.png",
            "Assets/Sprites/Characters/Player_Azul.png"
        };

        string prefabPath = "Assets/Resources/PlayerPrefab.prefab";

        Sprite[][] sheets = new Sprite[4][];
        for (int i = 0; i < 4; i++)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPaths[i]);
            List<Sprite> list = new List<Sprite>();
            foreach (Object a in assets)
            {
                if (a is Sprite s) list.Add(s);
            }

            // Ordenar: fila 0 arriba (y más grande) hacia abajo, y de izquierda a derecha
            list = list.OrderByDescending(s => Mathf.RoundToInt(s.rect.y))
                       .ThenBy(s => Mathf.RoundToInt(s.rect.x))
                       .ToList();

            if (list.Count < 16)
            {
                Debug.LogError($"Hoja {sheetPaths[i]} tiene menos de 16 sprites ({list.Count}). ¿Está cortada 4x13?");
                return;
            }

            sheets[i] = list.ToArray();
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError($"No se encontró {prefabPath}");
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);

        PlayerSpriteAnimator animator = contents.GetComponent<PlayerSpriteAnimator>();
        if (animator == null)
        {
            animator = contents.AddComponent<PlayerSpriteAnimator>();
        }

        SerializedObject so = new SerializedObject(animator);

        // Asignar SpriteRenderer
        SerializedProperty srProp = so.FindProperty("spriteRenderer");
        if (srProp != null)
        {
            srProp.objectReferenceValue = contents.GetComponentInChildren<SpriteRenderer>();
        }

        // Asignar skins[0..3]
        SerializedProperty skinsProp = so.FindProperty("skins");
        if (skinsProp == null || !skinsProp.isArray)
        {
            Debug.LogError("No se encontró la propiedad 'skins' en PlayerSpriteAnimator.");
            PrefabUtility.UnloadPrefabContents(contents);
            return;
        }

        skinsProp.arraySize = 4;

        for (int skin = 0; skin < 4; skin++)
        {
            SerializedProperty df = skinsProp.GetArrayElementAtIndex(skin);
            Sprite[] arr = sheets[skin];

            // Fila 0..3 -> Down, Left, Right, Up
            AssignFrames(df.FindPropertyRelative("down"), arr, 0);
            AssignFrames(df.FindPropertyRelative("left"), arr, 4);
            AssignFrames(df.FindPropertyRelative("right"), arr, 8);
            AssignFrames(df.FindPropertyRelative("up"), arr, 12);
        }

        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        PrefabUtility.UnloadPrefabContents(contents);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("LinkPlayerSprites OK: 4 skins x 4 direcciones x 4 frames enlazados en PlayerPrefab.");
    }

    private static void AssignFrames(SerializedProperty prop, Sprite[] arr, int startIndex)
    {
        if (prop == null) return;
        prop.arraySize = 4;
        for (int f = 0; f < 4; f++)
        {
            prop.GetArrayElementAtIndex(f).objectReferenceValue = arr[startIndex + f];
        }
    }
}