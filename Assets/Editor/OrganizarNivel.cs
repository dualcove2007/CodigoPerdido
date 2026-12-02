#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

/// <summary>
/// Menú: CodigoPerdido > Organizar escena (Nivel 1)
/// Ordena la jerarquía en grupos y coloca los objetos por zonas, apoyados en el suelo.
/// Se puede ejecutar las veces que quieras: siempre deja todo en el mismo orden.
/// Ctrl+Z deshace casi todo (aun así, haz commit antes).
/// </summary>
public static class OrganizarNivel
{
    // =====================================================================
    //  AJUSTA AQUÍ LAS POSICIONES (en unidades de Unity, eje X)
    //  Nivel de 96 unidades dividido en 5 zonas de 19.2:
    //  Z1 0-19.2 | Z2 19.2-38.4 | Z3 38.4-57.6 | Z4 57.6-76.8 | Z5 76.8-96
    // =====================================================================
    const float ZoneWidth = 19.2f;
    const float DefaultGroundTop = 3.15f;          // si no encuentra el objeto "Suelo"

    static readonly string[] ZoneNames =
    {
        "Z1_Entrada_Jardin", "Z2_Techo_Ingenieria", "Z3_Cafeteria", "Z4_Biblioteca", "Z5_Cancha_Jefe"
    };

    const float PlayerX = 2f;
    const float NpcX = 67f;                                              // Profesor Byte (Z4)
    static readonly float[] BugX = { 14f, 30f, 44f, 52f, 24f, 36f, 48f, 56f };
    static readonly float[] FlyingBugX = { 50f, 62f };
    static readonly float[] CheckpointX = { 21f, 40f, 58.5f, 78f };
    static readonly float[] FragmentX = { 34f, 54f, 90f };               // Z2, Z3, Z5
    static readonly float[] BatteryX = { 47f, 70f };

    // Monedas: grupos de 5 en arco
    static readonly float[] CoinGroupX = { 8f, 24f, 44f, 64f, 82f };
    const int CoinsPerGroup = 5;
    const float CoinSpacing = 1.3f;
    const float CoinBaseHeight = 1.0f;     // altura sobre el suelo (centro de la moneda)
    const float CoinArcHeight = 1.0f;      // cuánto sube el arco en el medio
    const float ItemHeight = 1.0f;         // fragmentos y baterías sobre el suelo
    const float FlyingBugHeight = 2.8f;    // altura media del Bug Volador sobre el suelo

    // Nombres de los grupos, en el orden en que quedan en la Hierarchy
    const string gEntorno = "--- ENTORNO ---";
    const string gPersonajes = "--- PERSONAJES ---";
    const string gEnemigos = "--- ENEMIGOS ---";
    const string gColeccionables = "--- COLECCIONABLES ---";
    const string gCheckpoints = "--- CHECKPOINTS ---";
    const string gObstaculos = "--- OBSTACULOS ---";
    const string gZonas = "--- ZONAS (guias) ---";
    const string gManagers = "--- MANAGERS ---";
    static readonly string[] GroupOrder =
        { gEntorno, gPersonajes, gEnemigos, gColeccionables, gCheckpoints, gObstaculos, gZonas, gManagers };

    const string UndoName = "Organizar escena";

    [MenuItem("CodigoPerdido/Organizar escena (Nivel 1)")]
    public static void Organizar()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        float groundTop = GroundTop();
        int warnings = 0;

        // --- grupos
        Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
        foreach (string n in GroupOrder) groups[n] = Group(n);

        // --- ENTORNO (objetos raíz por nombre)
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            string n = go.name;
            if (n == "Suelo" || n == "Global Light 2D" || n.StartsWith("01_nivel") || n.StartsWith("02_nivel"))
                Reparent(go.transform, groups[gEntorno]);
            else if (n == "EventSystem")
                Reparent(go.transform, groups[gManagers]);
        }

        // --- MANAGERS (en el origen para que no estén "regados")
        foreach (GameManager c in All<GameManager>()) { Reparent(c.transform, groups[gManagers]); PlaceAt(c.transform, 0f, 0f); }
        foreach (DialogueSystem c in All<DialogueSystem>()) { Reparent(c.transform, groups[gManagers]); PlaceAt(c.transform, 0f, 0f); }
        foreach (PauseMenu c in All<PauseMenu>()) { Reparent(c.transform, groups[gManagers]); PlaceAt(c.transform, 0f, 0f); }
        foreach (LevelBounds c in All<LevelBounds>()) { Reparent(c.transform, groups[gManagers]); PlaceAt(c.transform, 0f, 0f); }

        // --- PERSONAJES
        foreach (PlayerController c in All<PlayerController>())
        {
            Reparent(c.transform, groups[gPersonajes]);
            PlaceOnGround(c.transform, PlayerX, groundTop);
        }
        foreach (PixelCompanion c in All<PixelCompanion>())
        {
            Reparent(c.transform, groups[gPersonajes]);
            PlaceAt(c.transform, PlayerX - 1.2f, groundTop + 2.35f);
        }
        bool npcPlaced = false;
        foreach (NPCInteractable c in All<NPCInteractable>())
        {
            if (c.GetComponentInParent<PixelCompanion>() != null) continue;   // la zona de diálogo de Pixel
            Reparent(c.transform, groups[gPersonajes]);
            if (!npcPlaced) { PlaceOnGround(c.transform, NpcX, groundTop); npcPlaced = true; }
            else { Debug.LogWarning("[Organizar] Otro NPC sin posición asignada: " + c.name, c); warnings++; }
        }

        // --- ENEMIGOS
        List<EnemyPatrol> bugs = Sorted(All<EnemyPatrol>());
        for (int i = 0; i < bugs.Count; i++)
        {
            Reparent(bugs[i].transform, groups[gEnemigos]);
            Rename(bugs[i].gameObject, "BugRastrero_" + (i + 1).ToString("00"));
            if (i < BugX.Length) PlaceOnGround(bugs[i].transform, BugX[i], groundTop);
            else { Debug.LogWarning("[Organizar] No hay posición para " + bugs[i].name + " (agrega más valores a BugX).", bugs[i]); warnings++; }
        }
        List<FlyingEnemy> flyers = Sorted(All<FlyingEnemy>());
        for (int i = 0; i < flyers.Count; i++)
        {
            Reparent(flyers[i].transform, groups[gEnemigos]);
            Rename(flyers[i].gameObject, "BugVolador_" + (i + 1).ToString("00"));
            if (i < FlyingBugX.Length) PlaceAt(flyers[i].transform, FlyingBugX[i], groundTop + FlyingBugHeight);
            else { Debug.LogWarning("[Organizar] No hay posición para " + flyers[i].name, flyers[i]); warnings++; }
        }

        // --- COLECCIONABLES
        List<Collectible> coins = new List<Collectible>();
        List<Collectible> fragments = new List<Collectible>();
        List<Collectible> batteries = new List<Collectible>();
        foreach (Collectible c in All<Collectible>())
        {
            if (c.type == CollectibleType.Coin) coins.Add(c);
            else if (c.type == CollectibleType.Fragment) fragments.Add(c);
            else batteries.Add(c);
        }
        coins = Sorted(coins); fragments = Sorted(fragments); batteries = Sorted(batteries);

        for (int i = 0; i < coins.Count; i++)
        {
            Reparent(coins[i].transform, groups[gColeccionables]);
            Rename(coins[i].gameObject, "Moneda_" + (i + 1).ToString("00"));
            int g = i / CoinsPerGroup, idx = i % CoinsPerGroup;
            if (g >= CoinGroupX.Length) { Debug.LogWarning("[Organizar] No hay grupo para " + coins[i].name, coins[i]); warnings++; continue; }
            float x = CoinGroupX[g] + idx * CoinSpacing;
            float t = CoinsPerGroup > 1 ? (float)idx / (CoinsPerGroup - 1) : 0f;
            float y = groundTop + CoinBaseHeight + CoinArcHeight * Mathf.Sin(Mathf.PI * t);
            PlaceAt(coins[i].transform, x, y);
        }
        for (int i = 0; i < fragments.Count; i++)
        {
            Reparent(fragments[i].transform, groups[gColeccionables]);
            Rename(fragments[i].gameObject, "Fragmento_" + (i + 1).ToString("00"));
            if (i < FragmentX.Length) PlaceAt(fragments[i].transform, FragmentX[i], groundTop + ItemHeight);
            else { Debug.LogWarning("[Organizar] No hay posición para " + fragments[i].name, fragments[i]); warnings++; }
        }
        for (int i = 0; i < batteries.Count; i++)
        {
            Reparent(batteries[i].transform, groups[gColeccionables]);
            Rename(batteries[i].gameObject, "Bateria_" + (i + 1).ToString("00"));
            if (i < BatteryX.Length) PlaceAt(batteries[i].transform, BatteryX[i], groundTop + ItemHeight);
            else { Debug.LogWarning("[Organizar] No hay posición para " + batteries[i].name, batteries[i]); warnings++; }
        }

        // --- CHECKPOINTS
        List<Checkpoint> cps = Sorted(All<Checkpoint>());
        for (int i = 0; i < cps.Count; i++)
        {
            Reparent(cps[i].transform, groups[gCheckpoints]);
            Rename(cps[i].gameObject, "Checkpoint_" + (i + 1).ToString("00"));
            if (i < CheckpointX.Length) PlaceOnGround(cps[i].transform, CheckpointX[i], groundTop);
            else { Debug.LogWarning("[Organizar] No hay posición para " + cps[i].name, cps[i]); warnings++; }
        }

        // --- OBSTACULOS (solo se agrupan; tú decides dónde van)
        foreach (Hazard c in All<Hazard>()) Reparent(c.transform, groups[gObstaculos]);
        foreach (GlitchPlatform c in All<GlitchPlatform>()) Reparent(c.transform, groups[gObstaculos]);

        // --- ZONAS (marcadores para ver dónde empieza cada una)
        for (int i = 0; i < ZoneNames.Length; i++)
        {
            Transform z = FindChild(groups[gZonas], ZoneNames[i]);
            if (z == null)
            {
                GameObject go = new GameObject(ZoneNames[i]);
                Undo.RegisterCreatedObjectUndo(go, UndoName);
                z = go.transform;
                z.SetParent(groups[gZonas], false);
                Texture2D icon = EditorGUIUtility.IconContent("sv_label_" + (i % 8)).image as Texture2D;
                if (icon != null) EditorGUIUtility.SetIconForObject(go, icon);
            }
            PlaceAt(z, i * ZoneWidth, groundTop);
        }

        // --- orden de los grupos en la Hierarchy
        for (int i = 0; i < GroupOrder.Length; i++) groups[GroupOrder[i]].SetSiblingIndex(i);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("[Organizar] Listo. Suelo en Y=" + groundTop.ToString("0.00") + " | monedas: " + coins.Count +
                  ", fragmentos: " + fragments.Count + ", baterías: " + batteries.Count +
                  ", bugs: " + (bugs.Count + flyers.Count) + ", checkpoints: " + cps.Count +
                  " | avisos: " + warnings + ". Guarda la escena (Ctrl+S).");
    }

    // ------------------------------------------------------------------ utilidades

    static List<T> All<T>() where T : Component
    {
        List<T> list = new List<T>();
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            list.AddRange(root.GetComponentsInChildren<T>(true));
        return list;
    }

    static List<T> Sorted<T>(List<T> list) where T : Component
    {
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list;
    }

    /// <summary>Altura (Y) de la parte de arriba del objeto "Suelo".</summary>
    static float GroundTop()
    {
        foreach (Transform t in All<Transform>())
        {
            if (t.name != "Suelo") continue;
            BoxCollider2D box = t.GetComponent<BoxCollider2D>();
            if (box == null) continue;
            return t.position.y + (box.offset.y + box.size.y * 0.5f) * t.lossyScale.y;
        }
        Debug.LogWarning("[Organizar] No encontré el objeto 'Suelo' con BoxCollider2D. Uso Y=" + DefaultGroundTop);
        return DefaultGroundTop;
    }

    static Transform Group(string name)
    {
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == name) return go.transform;

        GameObject g = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(g, UndoName);
        return g.transform;
    }

    static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform c in parent) if (c.name == name) return c;
        return null;
    }

    /// <summary>Solo mueve objetos que están sueltos en la raíz (no toca hijos de otros objetos).</summary>
    static void Reparent(Transform t, Transform parent)
    {
        if (t == null || parent == null || t == parent) return;
        if (t.parent != null) return;
        Undo.SetTransformParent(t, parent, UndoName);
    }

    static void Rename(GameObject go, string newName)
    {
        if (go.name == newName) return;
        Undo.RecordObject(go, UndoName);
        go.name = newName;
    }

    static void PlaceAt(Transform t, float x, float y)
    {
        Undo.RecordObject(t, UndoName);
        t.position = new Vector3(x, y, t.position.z);
    }

    /// <summary>Pone el objeto en X y lo apoya en el suelo usando la base de su sprite.</summary>
    static void PlaceOnGround(Transform t, float x, float groundTop)
    {
        float offset = BottomOffset(t.gameObject);   // distancia del pivote a la base (se mide antes de mover)
        PlaceAt(t, x, groundTop + offset + 0.02f);
    }

    static float BottomOffset(GameObject go)
    {
        SpriteRenderer[] srs = go.GetComponentsInChildren<SpriteRenderer>();
        if (srs.Length == 0) return 0f;
        float minY = float.MaxValue;
        foreach (SpriteRenderer s in srs) minY = Mathf.Min(minY, s.bounds.min.y);
        return go.transform.position.y - minY;
    }
}
#endif
