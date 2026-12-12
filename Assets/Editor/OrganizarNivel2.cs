#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

/// <summary>
/// Menú: CodigoPerdido > Organizar escena (Nivel 2)
/// 1) CREA lo que falte (bugs, monedas, baterías, fragmentos, checkpoints) a partir de los prefabs.
/// 2) Ordena la jerarquía en grupos y coloca todo por zonas, apoyado en el suelo.
/// 3) Genera los obstáculos y plataformas (pinchos, barreras glitch, plataformas sólidas y glitch).
/// Se puede ejecutar las veces que quieras: siempre deja todo en el mismo orden y lo generado
/// (objetos "Gen_...") se borra y se vuelve a crear. Ctrl+Z deshace casi todo (aun así, haz commit antes).
/// </summary>
public static class OrganizarNivel2
{
    // =====================================================================
    //  AJUSTA AQUÍ LAS POSICIONES (en unidades de Unity, eje X)
    //  Nivel de 96 unidades dividido en 5 zonas de 19.2:
    //  Z1 0-19.2 | Z2 19.2-38.4 | Z3 38.4-57.6 | Z4 57.6-76.8 | Z5 76.8-96
    //  Regla de diseño: en cada zona primero van los peligros y al FINAL el fragmento (la recompensa).
    // =====================================================================
    const float ZoneWidth = 19.2f;
    const float DefaultGroundTop = 3.15f;          // si no encuentra el objeto "Suelo"

    static readonly string[] ZoneNames =
    {
        "Z1_Entrada_Cables", "Z2_Sala_Ventiladores", "Z3_Zona_Electrica", "Z4_Sala_Interruptores", "Z5_Sala_Raiz_Jefe"
    };
    // Nombres que tenían las guías cuando la escena era copia del nivel 1 (se renombran solas)
    static readonly string[] OldZoneNames =
    {
        "Z1_Entrada_Jardin", "Z2_Techo_Ingenieria", "Z3_Cafeteria", "Z4_Biblioteca", "Z5_Cancha_Jefe"
    };

    const string BackgroundPath = "Assets/Art/Backgrounds/escenarios/02_nivel2_completo.png";
    // Altura (Y) de la arista del piso DIBUJADO en el fondo del nivel 2 (fila 800 de 1080 px => 2.80).
    // En el nivel 1 el piso estaba en 3.15; el collider "Suelo" se quedó ahí y todo flotaba.
    const float VisualGroundTop = 2.80f;
    const float EnemySpeed = 3.2f;            // en el nivel 2 los bugs son más rápidos (en el nivel 1: 2)
    const string FinalSceneName = "Fin";      // no existe: el portal muestra la pantalla de victoria

    const float PlayerX = 2f;
    const float NpcX = 67f;                  // (sin uso en el nivel 2; se deja por compatibilidad)

    // ---- PASO 4: Zonas 1 a 4 diseñadas. La zona 5 (jefe) se llena en el paso siguiente. ----
    static readonly float[] BugX = { 13.5f, 45.8f, 70.6f, 68.3f };   // 45.8: Zona 3, entre las dos descargas | 70.6: Zona 4, guarda el interruptor azul | 68.3: Zona 4, arriba en la plataforma del interruptor verde
    // Altura de la superficie donde camina cada bug (0 = suelo). Los bugs dan la vuelta en los bordes de las plataformas.
    static readonly float[] BugLift = { 0f, 0f, 0f, 4.2f };
    const float BugPatrolDistance = 1.5f;
    // Zona 2: 23 (antes del ventilador) y 32 (antes del elevador) | Zona 3: 51 (antes de la 2.ª descarga)
    static readonly float[] FlyingBugX = { 23f, 32f, 51f, 61.5f };   // 61.5: Zona 4, sobre el interruptor rojo
    const float FlyingBugHeight = 3.0f;
    const float FlyingBugPatrol = 2f;

    static readonly float[] CheckpointX = { 18.5f, 38f, 57f, 76f };

    // Fragmentos: final de las zonas 2, 3 y 4 (el de la Zona 4 está detrás de la compuerta de los interruptores)
    static readonly float[] FragmentX = { 36.5f, 55.2f, 74.5f };
    static readonly float[] FragmentLift = { 4.2f, 1.2f, 0f };   // 1.º (Zona 2): plataforma alta del elevador | 2.º (Zona 3): flotando sobre los pinchos, bajo el arco eléctrico
    const float ItemHeight = 1.0f;

    // Baterías: { x } y altura de la superficie donde reposan (0 = suelo)
    static readonly float[] BatteryX = { 17.5f, 27.5f, 44.6f, 69.2f };
    static readonly float[] BatteryLift = { 4.2f, 0f, 0f, 4.2f };   // 69.2: Zona 4, junto al interruptor verde (arriba)      // 17.5: sobre la plataforma de DOBLE SALTO | 27.5: en el suelo, entre el ventilador y los pinchos

    // Monedas: { x inicial, altura sobre el suelo del punto más bajo, cantidad, altura del arco }
    const float CoinSpacing = 1.3f;
    static readonly float[][] CoinGroups =
    {
        new[] {  4.5f, 1.0f, 4f, 0.8f },   // calentamiento
        new[] {  8.4f, 1.3f, 3f, 1.0f },   // arco sobre los pinchos
        new[] { 15.3f, 4.6f, 2f, 0.0f },   // premio del doble salto
        new[] { 21.0f, 1.0f, 3f, 0.8f },   // Zona 2: antes del ventilador
        new[] { 28.7f, 1.3f, 3f, 1.0f },   // Zona 2: arco sobre los pinchos
        new[] { 40.3f, 1.0f, 3f, 0.8f },   // Zona 3: antes de la 1.ª descarga
        new[] { 48.2f, 1.3f, 3f, 1.0f },   // Zona 3: arco sobre los pinchos del medio
        new[] { 58.8f, 1.0f, 3f, 0.8f },   // Zona 4: entrada
        new[] { 63.3f, 2.9f, 3f, 0.6f },   // Zona 4: sobre las plataformas glitch
    };

    // Obstáculos { x centro, ancho }  (pinchos de cables)
    static readonly float[][] Spikes = { new[] { 10f, 2f }, new[] { 29.5f, 2f }, new[] { 49f, 2f }, new[] { 55.2f, 2f }, new[] { 64.5f, 3f } };   // 55.2: bajo el fragmento de la Zona 3 | 64.5: Zona 4, bajo las plataformas glitch
    // Barreras glitch intermitentes { x }
    // Descargas eléctricas de pared a pared (intermitentes, 1.2 s encendidas / 1.8 s apagadas, desfasadas 0.9 s).
    // Zona 3: van justo en las dos torres Tesla del fondo (x=43.2 y x=52.8): hay que cruzarlas cuando están apagadas.
    static readonly float[] Barriers = { 43.2f, 52.8f };
    // Plataformas sólidas { x centro, altura de la superficie sobre el suelo, ancho }
    static readonly float[][] Platforms = { new[] { 17.5f, 4.2f, 3f }, new[] { 36.5f, 4.2f, 3f }, new[] { 68.3f, 4.2f, 3f } };   // 17.5 y 36.5 piden doble salto | 68.3: Zona 4, la del interruptor verde
    // Paredes de cobertura para la pelea contra El Null (Zona 5): x de cada pared. Solidas, 3 de alto.
    // Te escondes detras para evitar los proyectiles (los proyectiles se destruyen al chocar con ellas).
    static readonly float[] CoverWalls = { 81.0f, 84.6f };
    const float CoverHeight = 3f;
    // Plataformas glitch { x centro, altura superficie, ancho, 1 = empieza visible / 0 = invisible }
    // Zona 4: escalera alterna sobre los pinchos que sube a la plataforma del interruptor verde.
    static readonly float[][] GlitchPlatforms = { new[] { 63.3f, 1.8f, 2f, 1f }, new[] { 65.6f, 3.0f, 2f, 0f } };

    // ---- Zona 4: Sala de Interruptores ----
    // Interruptores { x, altura de la superficie donde están (0 = suelo) }. Orden: rojo, verde, azul.
    // Los tres abren la compuerta de energía que protege el 3.er fragmento.
    static readonly string[] SwitchColors = { "rojo", "verde", "azul" };
    static readonly float[][] Switches = { new[] { 60.6f, 0f }, new[] { 67.6f, 4.2f }, new[] { 72.4f, 0f } };
    const float SwitchSpriteHeight = 1.12f;   // 112 px a 100 px/unidad
    const float DoorX = 73.6f;
    const float DoorHeight = 7.6f;
    const float PistaZ4X = 58.4f;            // Pixel explica los interruptores al entrar en la Zona 4
    const string ObjectsFolder = "Assets/Art/objetos/";

    // Plataformas móviles { x centro, altura inicial de la superficie, ancho, desplazamiento X, desplazamiento Y, velocidad, espera en extremos }
    // Zona 2: elevador que sube de 0.9 a 4.2 y deja al jugador junto a la plataforma del fragmento.
    static readonly float[][] MovingPlatforms = { new[] { 33.3f, 0.9f, 3f, 0f, 3.3f, 1.6f, 0.6f } };

    // Ventiladores { x, tiempo encendido, tiempo apagado, desfase }: soplan hacia la IZQUIERDA (contra el jugador).
    // Zona 2: uno a la entrada; hay que cruzarlo saltando cuando está apagado (o aguantando el viento).
    static readonly float[][] Fans = { new[] { 25.5f, 3f, 2f, 0f } };

    const float SpikeHeight = 0.6f;
    const float BarrierHeight = 7.6f;
    const float PlatformThickness = 0.48f;
    const string GeneratedPrefix = "Gen_";
    const string ArtFolder = "Assets/Art/obstaculos/";

    const string PrefabBug = "Assets/Prefabs/bug_rastrero.prefab";
    const string PrefabFlyer = "Assets/Prefabs/bug_volador.prefab";
    const string PrefabFan = "Assets/Prefabs/Ventilador.prefab";
    const string PrefabCoin = "Assets/Prefabs/Moneda.prefab";
    const string PrefabBattery = "Assets/Prefabs/Bateria.prefab";
    const string PrefabFragment = "Assets/Prefabs/Fragmento.prefab";
    const string CheckpointOff = "Assets/Art/objetos/checkpoint_inactivo.png";
    const string CheckpointOn = "Assets/Art/objetos/checkpoint_activo.png";

    // Nombres de los grupos, en el orden en que quedan en la Hierarchy
    const string gEntorno = "--- ENTORNO ---";
    const string gPersonajes = "--- PERSONAJES ---";
    const string gEnemigos = "--- ENEMIGOS ---";
    const string gColeccionables = "--- COLECCIONABLES ---";
    const string gCheckpoints = "--- CHECKPOINTS ---";
    const string gObstaculos = "--- OBSTACULOS ---";
    const string gPlataformas = "--- PLATAFORMAS ---";
    const string gZonas = "--- ZONAS (guias) ---";
    const string gManagers = "--- MANAGERS ---";
    static readonly string[] GroupOrder =
        { gEntorno, gPersonajes, gEnemigos, gColeccionables, gCheckpoints, gObstaculos, gPlataformas, gZonas, gManagers };

    const string UndoName = "Organizar escena";

    [MenuItem("CodigoPerdido/Organizar escena (Nivel 2)")]
    public static void Organizar()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        FixGround();
        float groundTop = GroundTop();
        int warnings = 0;
        int trimmed = 0;

        // --- grupos
        Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
        foreach (string n in GroupOrder) groups[n] = Group(n);

        // --- CREAR lo que falte (a partir de los prefabs) antes de colocar
        int created = 0;
        created += EnsureInstances<EnemyPatrol>(PrefabBug, BugX.Length, null, e => e.patrolDistance = BugPatrolDistance);
        created += EnsureInstances<FlyingEnemy>(PrefabFlyer, FlyingBugX.Length, null, null);
        created += EnsureInstances<WindFan>(PrefabFan, Fans.Length, null, null);
        created += EnsureInstances<Collectible>(PrefabCoin, TotalCoins(), c => c.type == CollectibleType.Coin, null);
        created += EnsureInstances<Collectible>(PrefabFragment, FragmentX.Length, c => c.type == CollectibleType.Fragment, null);
        created += EnsureInstances<Collectible>(PrefabBattery, BatteryX.Length, c => c.type == CollectibleType.Battery, null);
        created += EnsureCheckpoints(CheckpointX.Length);

        // --- ENTORNO (objetos raíz por nombre)
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            string n = go.name;
            if (n == "Suelo" || n == "Global Light 2D" || n.StartsWith("01_nivel") || n.StartsWith("02_nivel"))
                Reparent(go.transform, groups[gEntorno]);
            else if (n == "EventSystem")
                Reparent(go.transform, groups[gManagers]);
        }

        SetupLevel2Basics(groups);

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
            if (c.name.StartsWith(GeneratedPrefix)) continue;                // pistas generadas (se recrean solas)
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
            if (i < BugX.Length) { PlaceOnGround(bugs[i].transform, BugX[i], groundTop + BugLift[i]); Undo.RecordObject(bugs[i], UndoName); bugs[i].speed = EnemySpeed; }
            else { DestroyExtra(bugs[i]); trimmed++; }
        }
        List<FlyingEnemy> flyers = Sorted(All<FlyingEnemy>());
        for (int i = 0; i < flyers.Count; i++)
        {
            Reparent(flyers[i].transform, groups[gEnemigos]);
            Rename(flyers[i].gameObject, "BugVolador_" + (i + 1).ToString("00"));
            if (i < FlyingBugX.Length) { PlaceAt(flyers[i].transform, FlyingBugX[i], groundTop + FlyingBugHeight); Undo.RecordObject(flyers[i], UndoName); flyers[i].speed = EnemySpeed; flyers[i].patrolDistance = FlyingBugPatrol; }
            else { DestroyExtra(flyers[i]); trimmed++; }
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

        List<Vector2> coinSlots = CoinPositions(groundTop);
        for (int i = 0; i < coins.Count; i++)
        {
            Reparent(coins[i].transform, groups[gColeccionables]);
            Rename(coins[i].gameObject, "Moneda_" + (i + 1).ToString("00"));
            if (i >= coinSlots.Count) { DestroyExtra(coins[i]); trimmed++; continue; }
            PlaceAt(coins[i].transform, coinSlots[i].x, coinSlots[i].y);
        }
        for (int i = 0; i < fragments.Count; i++)
        {
            Reparent(fragments[i].transform, groups[gColeccionables]);
            Rename(fragments[i].gameObject, "Fragmento_" + (i + 1).ToString("00"));
            if (i < FragmentX.Length) PlaceAt(fragments[i].transform, FragmentX[i], groundTop + FragmentLift[i] + ItemHeight);
            else { DestroyExtra(fragments[i]); trimmed++; }
        }
        for (int i = 0; i < batteries.Count; i++)
        {
            Reparent(batteries[i].transform, groups[gColeccionables]);
            Rename(batteries[i].gameObject, "Bateria_" + (i + 1).ToString("00"));
            if (i < BatteryX.Length) PlaceAt(batteries[i].transform, BatteryX[i], groundTop + BatteryLift[i] + ItemHeight);
            else { DestroyExtra(batteries[i]); trimmed++; }
        }

        // --- CHECKPOINTS
        List<Checkpoint> cps = Sorted(All<Checkpoint>());
        for (int i = 0; i < cps.Count; i++)
        {
            Reparent(cps[i].transform, groups[gCheckpoints]);
            Rename(cps[i].gameObject, "Checkpoint_" + (i + 1).ToString("00"));
            if (i < CheckpointX.Length) PlaceOnGround(cps[i].transform, CheckpointX[i], groundTop);
            else { DestroyExtra(cps[i]); trimmed++; }
        }

        // --- OBSTACULOS (solo se agrupan; tú decides dónde van)
        foreach (Hazard c in All<Hazard>()) Reparent(c.transform, groups[gObstaculos]);
        foreach (GlitchPlatform c in All<GlitchPlatform>()) Reparent(c.transform, groups[gObstaculos]);

        // --- Ventiladores (de la lista Fans) y plataformas móviles (se generan más abajo)
        List<WindFan> fans = Sorted(All<WindFan>());
        for (int i = 0; i < fans.Count; i++)
        {
            Reparent(fans[i].transform, groups[gObstaculos]);
            Rename(fans[i].gameObject, "Ventilador_" + (i + 1).ToString("00"));
            if (i >= Fans.Length) { DestroyExtra(fans[i]); trimmed++; continue; }

            float[] f = Fans[i];
            PlaceOnGround(fans[i].transform, f[0], groundTop);
            Undo.RecordObject(fans[i], UndoName);
            fans[i].direction = new Vector2(-1f, 0f);
            fans[i].intermittent = true;
            fans[i].onTime = f[1];
            fans[i].offTime = f[2];
            fans[i].startOffset = f[3];
        }
        // La plataforma móvil de prueba se reemplaza por las de la lista MovingPlatforms
        foreach (MovingPlatform c in All<MovingPlatform>())
        {
            if (c.name.StartsWith(GeneratedPrefix)) continue;
            DestroyExtra(c); trimmed++;
        }

        // --- OBSTACULOS y PLATAFORMAS generados (se borran y se recrean en cada ejecución)
        int generated = GenerateObstacles(groups[gObstaculos], groups[gPlataformas], groundTop);

        // --- ZONAS (marcadores para ver dónde empieza cada una)
        for (int i = 0; i < ZoneNames.Length; i++)
        {
            Transform z = FindChild(groups[gZonas], ZoneNames[i]);
            if (z == null)
            {
                Transform old = FindChild(groups[gZonas], OldZoneNames[i]);
                if (old != null) { Rename(old.gameObject, ZoneNames[i]); z = old; }
            }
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
                  " | creados: " + created + ", obstáculos/plataformas generados: " + generated +
                  " | sobrantes del nivel 1 borrados: " + trimmed + " | avisos: " + warnings + ". Guarda la escena (Ctrl+S).");
    }

    // ------------------------------------------------------------------ crear lo que falta

    static int TotalCoins()
    {
        int n = 0;
        foreach (float[] g in CoinGroups) n += Mathf.RoundToInt(g[2]);
        return n;
    }

    /// <summary>Posición (x, y) de cada moneda, grupo por grupo, en un arco suave.</summary>
    static List<Vector2> CoinPositions(float groundTop)
    {
        List<Vector2> list = new List<Vector2>();
        foreach (float[] g in CoinGroups)
        {
            int n = Mathf.RoundToInt(g[2]);
            for (int i = 0; i < n; i++)
            {
                float t = n > 1 ? (float)i / (n - 1) : 0f;
                float x = g[0] + i * CoinSpacing;
                float y = groundTop + g[1] + g[3] * Mathf.Sin(Mathf.PI * t);
                list.Add(new Vector2(x, y));
            }
        }
        return list;
    }

    /// <summary>Si hay menos de 'needed' objetos (que cumplan 'match'), instancia el prefab hasta llegar.</summary>
    static int EnsureInstances<T>(string prefabPath, int needed, System.Predicate<T> match, System.Action<T> setup) where T : Component
    {
        int have = 0;
        foreach (T c in All<T>()) if (match == null || match(c)) have++;
        if (have >= needed) return 0;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("[Organizar] No encontré el prefab " + prefabPath + ". No se crearon " + typeof(T).Name + " nuevos.");
            return 0;
        }

        int made = 0;
        for (int i = have; i < needed; i++)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            T comp = go.GetComponentInChildren<T>();
            if (comp != null && setup != null) setup(comp);
            made++;
        }
        return made;
    }

    /// <summary>Checkpoints: clona uno existente; si no hay ninguno, lo construye con los sprites del proyecto.</summary>
    static int EnsureCheckpoints(int needed)
    {
        List<Checkpoint> existing = All<Checkpoint>();
        int made = 0;
        for (int i = existing.Count; i < needed; i++)
        {
            GameObject go;
            if (existing.Count > 0)
            {
                go = UnityEngine.Object.Instantiate(existing[0].gameObject);
            }
            else
            {
                Sprite off = AssetDatabase.LoadAssetAtPath<Sprite>(CheckpointOff);
                Sprite on = AssetDatabase.LoadAssetAtPath<Sprite>(CheckpointOn);
                if (off == null) { Debug.LogWarning("[Organizar] No encontré " + CheckpointOff + ". No se crearon checkpoints."); return made; }

                go = new GameObject("Checkpoint");
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = off;
                sr.sortingOrder = 4;
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(1.2f, 2.2f);
                box.offset = new Vector2(0f, 0.6f);
                Checkpoint cp = go.AddComponent<Checkpoint>();
                cp.inactiveSprite = off;
                cp.activeSprite = on;
            }
            go.name = "Checkpoint";
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            made++;
        }
        return made;
    }

    // ------------------------------------------------------------------ obstáculos y plataformas

    static int GenerateObstacles(Transform obstaclesGroup, Transform platformsGroup, float groundTop)
    {
        ClearGenerated(obstaclesGroup);
        ClearGenerated(platformsGroup);

        Sprite spikeSprite = LoadSprite(ArtFolder + "pinchos_glitch.png");
        Sprite barrierSprite = LoadSprite(ArtFolder + "barrera_glitch.png");
        Sprite platformSprite = LoadSprite(ArtFolder + "plataforma.png");
        Sprite glitchSprite = LoadSprite(ArtFolder + "plataforma_glitch.png");

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0) Debug.LogWarning("[Organizar] No existe la Layer 'Ground': las plataformas no servirán de suelo.");

        int count = 0;

        // Pinchos
        if (spikeSprite != null)
        {
            for (int i = 0; i < Spikes.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Spikes[i][1]));
                GameObject go = NewGenerated("Pinchos_" + (i + 1).ToString("00"), obstaclesGroup, new Vector3(Spikes[i][0], groundTop, 0f));
                AddTiles(go.transform, spikeSprite, n, 1f, SpikeHeight * 0.5f, 4);
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(n * 0.9f, SpikeHeight * 0.7f);
                box.offset = new Vector2(0f, SpikeHeight * 0.35f);
                go.AddComponent<Hazard>();
                count++;
            }
        }

        // Barreras glitch intermitentes
        if (barrierSprite != null)
        {
            for (int i = 0; i < Barriers.Length; i++)
            {
                GameObject go = NewGenerated("Barrera_" + (i + 1).ToString("00"), obstaclesGroup,
                    new Vector3(Barriers[i], groundTop + BarrierHeight * 0.5f, 0f));
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = barrierSprite;
                sr.sortingOrder = 4;
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(0.55f, BarrierHeight);
                Hazard h = go.AddComponent<Hazard>();
                h.intermittent = true;
                h.onTime = 1.2f;
                h.offTime = 1.8f;
                h.warnTime = 0.5f;
                h.startOffset = i * 0.9f;
                count++;
            }
        }

        // Plataformas sólidas (de un solo sentido: se puede subir desde abajo)
        if (platformSprite != null)
        {
            for (int i = 0; i < Platforms.Length; i++)
            {
                GameObject go = MakePlatform("Plataforma_" + (i + 1).ToString("00"), platformsGroup, platformSprite,
                    Platforms[i][0], groundTop + Platforms[i][1], Platforms[i][2], groundLayer);
                count++;
            }
        }

        // Paredes de cobertura (Zona 5, jefe)
        if (platformSprite != null)
        {
            for (int i = 0; i < CoverWalls.Length; i++)
            {
                float wallX = CoverWalls[i];
                GameObject wall = NewGenerated("Pared_Cobertura_" + (i + 1).ToString("00"), platformsGroup,
                    new Vector3(wallX, groundTop + CoverHeight * 0.5f, 0f));
                if (groundLayer >= 0) wall.layer = groundLayer;
                for (int k = 0; k < 3; k++)
                {
                    GameObject t = new GameObject("tile");
                    t.transform.SetParent(wall.transform, false);
                    t.transform.localPosition = new Vector3(0f, (k - 1) * 1f, 0f);
                    t.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    SpriteRenderer tsr = t.AddComponent<SpriteRenderer>();
                    tsr.sprite = platformSprite;
                    tsr.sortingOrder = 2;
                }
                BoxCollider2D wbox = wall.AddComponent<BoxCollider2D>();
                wbox.size = new Vector2(PlatformThickness, CoverHeight);
                count++;
            }
        }

        // Plataformas glitch (aparecen y desaparecen)
        if (glitchSprite != null)
        {
            for (int i = 0; i < GlitchPlatforms.Length; i++)
            {
                float[] g = GlitchPlatforms[i];
                GameObject go = MakePlatform("PlataformaGlitch_" + (i + 1).ToString("00"), platformsGroup, glitchSprite,
                    g[0], groundTop + g[1], g[2], groundLayer);
                GlitchPlatform gp = go.AddComponent<GlitchPlatform>();
                gp.interval = 2f;
                gp.startVisible = g[3] > 0.5f;
                gp.startOffset = 0f;
                count++;
            }
        }

        // Plataformas móviles (elevadores / vaivenes)
        if (platformSprite != null)
        {
            for (int i = 0; i < MovingPlatforms.Length; i++)
            {
                float[] m = MovingPlatforms[i];
                GameObject go = MakePlatform("PlataformaMovil_" + (i + 1).ToString("00"), platformsGroup, platformSprite,
                    m[0], groundTop + m[1], m[2], groundLayer);
                MovingPlatform mp = go.AddComponent<MovingPlatform>();   // añade solo el Rigidbody2D (Kinematic)
                mp.offset = new Vector2(m[3], m[4]);
                mp.speed = m[5];
                mp.waitTime = m[6];
                count++;
            }
        }

        count += GenerateSwitchRoom(obstaclesGroup, groundTop);
        return count;
    }

    /// <summary>Plataforma de un solo sentido. 'surfaceY' es la altura (Y) de la cara de arriba.</summary>
    static GameObject MakePlatform(string name, Transform parent, Sprite tile, float centerX, float surfaceY, float width, int layer)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(width));
        GameObject go = NewGenerated(name, parent, new Vector3(centerX, surfaceY - PlatformThickness * 0.5f, 0f));
        if (layer >= 0) go.layer = layer;
        AddTiles(go.transform, tile, n, 1f, 0f, 2);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(n, PlatformThickness);
        box.usedByEffector = true;

        PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.useSideFriction = false;
        eff.surfaceArc = 160f;
        return go;
    }

    /// <summary>Zona 4: tres interruptores + la compuerta de energía que abren + la pista de Pixel.</summary>
    static int GenerateSwitchRoom(Transform group, float groundTop)
    {
        int count = 0;
        List<SwitchLever> levers = new List<SwitchLever>();

        for (int i = 0; i < Switches.Length; i++)
        {
            string color = SwitchColors[i];
            Sprite off = LoadSprite(ObjectsFolder + "interruptor_" + color + "_off.png");
            Sprite on = LoadSprite(ObjectsFolder + "interruptor_" + color + "_on.png");
            if (off == null || on == null) continue;

            float surface = groundTop + Switches[i][1];
            GameObject go = NewGenerated("Interruptor_" + char.ToUpper(color[0]) + color.Substring(1), group,
                new Vector3(Switches[i][0], surface + SwitchSpriteHeight * 0.5f, 0f));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = off;
            sr.sortingOrder = 4;
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.6f, 1.6f);                // zona para pulsar E (un poco más grande que el sprite)
            box.offset = new Vector2(0f, 0.2f);
            SwitchLever lever = go.AddComponent<SwitchLever>();
            lever.offSprite = off;
            lever.onSprite = on;
            lever.switchName = char.ToUpper(color[0]) + color.Substring(1);
            levers.Add(lever);
            count++;
        }

        // Compuerta de energía (muro sólido hecho de tiles verticales)
        Sprite doorTile = LoadSprite(ObjectsFolder + "compuerta_energia.png");
        if (doorTile != null)
        {
            GameObject door = NewGenerated("Compuerta_Interruptores", group, new Vector3(DoorX, groundTop + DoorHeight * 0.5f, 0f));
            int n = Mathf.CeilToInt(DoorHeight);
            for (int i = 0; i < n; i++)
            {
                GameObject t = new GameObject("tile");
                t.transform.SetParent(door.transform, false);
                t.transform.localPosition = new Vector3(0f, -DoorHeight * 0.5f + 0.5f + i, 0f);
                SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
                sr.sprite = doorTile;
                sr.sortingOrder = 5;
            }
            BoxCollider2D box = door.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.48f, DoorHeight);
            SwitchDoor sd = door.AddComponent<SwitchDoor>();
            sd.switches = levers.ToArray();
            count++;
        }

        // Pista de Pixel al entrar en la Zona 4 (zona invisible que abre un diálogo una sola vez)
        GameObject pista = NewGenerated("Pista_Z4", group, new Vector3(PistaZ4X, groundTop + 3f, 0f));
        BoxCollider2D pbox = pista.AddComponent<BoxCollider2D>();
        pbox.isTrigger = true;
        pbox.size = new Vector2(1f, 6f);
        NPCInteractable npc = pista.AddComponent<NPCInteractable>();
        npc.npcName = "Pixel";
        npc.autoStart = true;
        npc.lines = new[]
        {
            "\"¡La Sala de Interruptores! Esa compuerta de energía protege el último fragmento.\"",
            "\"Hay que encender los TRES interruptores: rojo, verde y azul. Acércate y pulsa E.\"",
            "\"El verde está arriba... las plataformas glitch parpadean, ¡salta cuando estén sólidas!\""
        };
        count++;

        return count;
    }

    static GameObject NewGenerated(string name, Transform parent, Vector3 position)
    {
        GameObject go = new GameObject(GeneratedPrefix + name);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        return go;
    }

    /// <summary>Pone 'count' copias del sprite en fila, centradas en el objeto.</summary>
    static void AddTiles(Transform parent, Sprite tile, int count, float tileWidth, float localY, int sortingOrder)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject t = new GameObject("tile");
            t.transform.SetParent(parent, false);
            t.transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * tileWidth, localY, 0f);
            SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
            sr.sprite = tile;
            sr.sortingOrder = sortingOrder;
        }
    }

    static void ClearGenerated(Transform group)
    {
        if (group == null) return;
        for (int i = group.childCount - 1; i >= 0; i--)
        {
            Transform c = group.GetChild(i);
            if (c.name.StartsWith(GeneratedPrefix)) Undo.DestroyObjectImmediate(c.gameObject);
        }
    }

    /// <summary>Carga un PNG como sprite pixel-art (100 píxeles por unidad, sin suavizado).</summary>
    static Sprite LoadSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            Debug.LogWarning("[Organizar] No encontré " + path + " (copia la carpeta Assets/Art/obstaculos al proyecto).");
            return null;
        }

        bool dirty = ti.textureType != TextureImporterType.Sprite
                     || ti.filterMode != FilterMode.Point
                     || !Mathf.Approximately(ti.spritePixelsPerUnit, 100f)
                     || ti.mipmapEnabled
                     || ti.textureCompression != TextureImporterCompression.Uncompressed;
        if (dirty)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ------------------------------------------------------------------ ajustes propios del nivel 2

    static void SetupLevel2Basics(Dictionary<string, Transform> groups)
    {
        // Fondo del nivel 2 (cambia el sprite del fondo que venía copiado del nivel 1)
        Sprite bg = LoadSprite(BackgroundPath);
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform t = go.transform;
            if (go.name.StartsWith("--- ")) t = FindBackground(go.transform);
            if (t == null || !(t.name.StartsWith("01_nivel") || t.name.StartsWith("02_nivel"))) continue;
            SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && bg != null)
            {
                Undo.RecordObject(sr, UndoName);
                sr.sprite = bg;
                Rename(sr.gameObject, "02_nivel2_completo_0");
            }
        }

        // Doble salto desbloqueado (lo da Pixel al empezar el nivel 2)
        foreach (PlayerController p in All<PlayerController>())
        {
            Undo.RecordObject(p, UndoName);
            p.doubleJumpUnlocked = true;
        }

        // Diálogo de Pixel para el nivel 2
        foreach (NPCInteractable n in All<NPCInteractable>())
        {
            if (n.GetComponentInParent<PixelCompanion>() == null) continue;
            SerializedObject so = new SerializedObject(n);
            SerializedProperty lines = so.FindProperty("lines");
            string[] text =
            {
                "\"¡Lo logramos! Este es el Servidor Corrupto, el corazón de tu juego.\"",
                "\"Con los fragmentos que recuperaste te actualicé: ¡ahora tienes DOBLE SALTO!\"",
                "\"Pulsa Espacio otra vez en el aire. Los cables y ventiladores no perdonan.\"",
                "\"Faltan tres fragmentos. Con todos, se abrirá la compuerta de la Sala Raíz.\""
            };
            lines.arraySize = text.Length;
            for (int i = 0; i < text.Length; i++) lines.GetArrayElementAtIndex(i).stringValue = text[i];
            SerializedProperty auto = so.FindProperty("autoStart");
            if (auto != null) auto.boolValue = true;
            so.ApplyModifiedProperties();
        }

        // Portal: provisional. Se abre con los 3 fragmentos y lleva a la pantalla de victoria.
        // (En el Paso 4 lo abrirá el jefe El Null.)
        foreach (LevelPortal p in All<LevelPortal>())
        {
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("nextSceneName").stringValue = FinalSceneName;
            so.FindProperty("startClosed").boolValue = true;
            so.FindProperty("openWhenAllFragments").boolValue = true;
            so.ApplyModifiedProperties();
            Reparent(p.transform, groups[gEntorno]);
            PlaceOnGround(p.transform, 93f, GroundTop());
        }
    }

    /// <summary>Baja/sube el objeto "Suelo" para que su parte de arriba coincida con el piso dibujado del fondo.</summary>
    static void FixGround()
    {
        float current = GroundTop();
        float delta = VisualGroundTop - current;
        if (Mathf.Abs(delta) < 0.001f) return;
        foreach (Transform t in All<Transform>())
        {
            if (t.name != "Suelo" || t.GetComponent<BoxCollider2D>() == null) continue;
            Undo.RecordObject(t, UndoName);
            t.position += new Vector3(0f, delta, 0f);
            return;
        }
    }

    static Transform FindBackground(Transform group)
    {
        foreach (Transform c in group)
            if (c.name.StartsWith("01_nivel") || c.name.StartsWith("02_nivel")) return c;
        return null;
    }

    /// <summary>Borra un objeto sobrante (con todo y su prefab) que venía del nivel 1.</summary>
    static void DestroyExtra(Component c)
    {
        if (c == null) return;
        GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(c.gameObject);
        if (root == null) root = c.gameObject;
        Undo.DestroyObjectImmediate(root);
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
