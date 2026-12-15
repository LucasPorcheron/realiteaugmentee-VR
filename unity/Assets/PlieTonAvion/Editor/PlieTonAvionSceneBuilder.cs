using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menu « Plie ton avion > Créer la scène » : fabrique en un clic tout ce qui est propre au projet
// (cadre, modèle de feuille, deux panneaux avec textes et boutons, sons, StepManager déjà branché).
// Ce qui vient du Meta XR SDK (Camera Rig, Passthrough, mains, poke, grab) s'ajoute ensuite à la main :
// voir docs/GUIDE-UNITY.md.
public static class PlieTonAvionSceneBuilder
{
    const string Root = "Assets/PlieTonAvion";

    static readonly Color PanelBg = new Color(0.086f, 0.102f, 0.133f, 0.88f);
    static readonly Color Accent = new Color(0.30f, 0.64f, 1f);
    static readonly Color Ok = new Color(0.32f, 0.83f, 0.54f);
    static readonly Color Mute = new Color(0.72f, 0.75f, 0.80f);
    static readonly Color Ghost = new Color(0.20f, 0.24f, 0.30f);
    static Sprite round;

    class Mats { public Material front, back, moving, edge, line, handle; }

    [MenuItem("Plie ton avion/Créer la scène (cadre, modèle, panneaux)")]
    public static void Build()
    {
        if (!CheckTmp()) return;
        round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var m = CreateMaterials();

        var root = new GameObject("PlieTonAvion");
        Undo.RegisterCreatedObjectUndo(root, "Créer Plie ton avion");

        // ---------- Table : cadre + modèle ----------
        var table = new GameObject("TableAnchor");
        table.transform.SetParent(root.transform, false);
        table.transform.localPosition = new Vector3(0f, 0.75f, 0.5f);
        table.AddComponent<KeepFlat>();
        AddKinematicBody(table);
        var placeTable = table.AddComponent<PlaceInFrontOfUser>();
        placeTable.forward = 0.45f; placeTable.up = -0.5f; placeTable.right = -0.1f;

        var knob = GameObject.CreatePrimitive(PrimitiveType.Cube);
        knob.name = "Handle (pincer pour déplacer le cadre)";
        knob.transform.SetParent(table.transform, false);
        knob.transform.localPosition = new Vector3(-FoldingData.W / 2f - 0.035f, 0.012f, -FoldingData.H / 2f + 0.02f);
        knob.transform.localScale = new Vector3(0.035f, 0.024f, 0.035f);
        knob.GetComponent<Renderer>().sharedMaterial = m.handle;

        var guideGo = new GameObject("GuideFrame");
        guideGo.transform.SetParent(table.transform, false);
        var guide = guideGo.AddComponent<GuideFrame>();
        guide.lineMaterial = m.line;

        var paperGo = new GameObject("PaperModel");
        paperGo.transform.SetParent(table.transform, false);
        paperGo.transform.localPosition = new Vector3(0.30f, 0f, 0f);
        var paper = paperGo.AddComponent<PaperFolder>();
        paper.frontMaterial = m.front; paper.backMaterial = m.back; paper.movingMaterial = m.moving;
        paper.edgeMaterial = m.edge; paper.lineMaterial = m.line;
        guide.paper = paper;

        var manager = root.AddComponent<StepManager>();
        manager.paper = paper;
        manager.guide = guide;
        manager.hideDuringTraining = new[] { knob };

        // ---------- Panneau du fond ----------
        var far = CreatePanel("FarPanel", root.transform, 640, 760, 0.001f, m.handle);
        var farPlace = far.root.AddComponent<PlaceInFrontOfUser>();
        farPlace.forward = 1.1f; farPlace.up = -0.05f; farPlace.right = 0.05f;
        far.root.AddComponent<FaceUser>();

        manager.farTitle = Text(far.content, "Title", "Formation pliage", 42, Color.white, true);
        manager.farInstruction = Text(far.content, "Instruction", "Pose ta feuille A4 dans le cadre, puis appuie sur Lancer.", 30, Color.white);
        manager.farTip = Text(far.content, "Tip", "", 24, Mute);
        manager.farTip.fontStyle = FontStyles.Italic;
        Text(far.content, "StepsHeader", "Étapes", 26, Accent, true);
        int rowCount = FoldingData.StepCount + 1; // + la ligne « Fin »
        manager.rows = new StepManager.StepRow[rowCount];
        for (int i = 0; i < rowCount; i++) manager.rows[i] = StepRow(far.content, i);

        // ---------- Panneau à portée de main ----------
        var near = CreatePanel("NearPanel", root.transform, 540, 500, 0.0007f, m.handle);
        var nearPlace = near.root.AddComponent<PlaceInFrontOfUser>();
        nearPlace.forward = 0.42f; nearPlace.right = -0.34f; nearPlace.up = -0.36f;
        near.root.AddComponent<FaceUser>().tilt = 25f;

        // Début
        var start = Group(near.content, "StartGroup");
        Text(start, "Title", "Plie ton avion", 44, Color.white, true).alignment = TextAlignmentOptions.Center;
        Text(start, "Text", "Pose ta vraie feuille dans le cadre en pointillés, puis lance la formation.", 26, Mute).alignment = TextAlignmentOptions.Center;
        var bStart = Button(start, "LaunchButton", "Lancer", Accent, 100, 40);

        // Étapes
        var steps = Group(near.content, "StepsGroup");
        manager.chronoText = Text(steps, "Chrono", "0:00", 64, Color.white, true);
        manager.chronoText.alignment = TextAlignmentOptions.Center;
        manager.stepCounterText = Text(steps, "Counter", "Étape 1 sur 5", 26, Mute);
        manager.stepCounterText.alignment = TextAlignmentOptions.Center;
        manager.progressFill = ProgressBar(steps);
        var row1 = Row(steps, "Row1");
        var bPrev = Button(row1, "PreviousButton", "Précédent", Ghost, 84, 30);
        var bNext = Button(row1, "NextButton", "Suivant", Accent, 84, 32);
        var row2 = Row(steps, "Row2");
        var bFirst = Button(row2, "FirstButton", "Début", Ghost, 64, 26);
        var bEnd = Button(row2, "EndButton", "Fin", Ghost, 64, 26);
        manager.previousButton = bPrev.button;
        manager.nextLabel = bNext.label;

        // Fin
        var end = Group(near.content, "EndGroup");
        Text(end, "Bravo", "Bravo !", 44, Ok, true).alignment = TextAlignmentOptions.Center;
        manager.endTimeText = Text(end, "Time", "0:00", 64, Ok, true);
        manager.endTimeText.alignment = TextAlignmentOptions.Center;
        manager.endDetailText = Text(end, "Detail", "", 20, Mute);
        var bRestart = Button(end, "RestartButton", "Recommencer", Accent, 84, 32);

        manager.startGroup = start.gameObject;
        manager.stepsGroup = steps.gameObject;
        manager.endGroup = end.gameObject;
        steps.gameObject.SetActive(false);
        end.gameObject.SetActive(false);

        // ---------- Sons + raccourcis ----------
        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;
        manager.audioSource = audio;
        manager.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/clic.wav");
        manager.successClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/succes.wav");
        root.AddComponent<ControllerShortcuts>().manager = manager;

        // ---------- Boutons -> StepManager ----------
        UnityEventTools.AddPersistentListener(bStart.button.onClick, manager.StartTraining);
        UnityEventTools.AddPersistentListener(bPrev.button.onClick, manager.Previous);
        UnityEventTools.AddPersistentListener(bNext.button.onClick, manager.Next);
        UnityEventTools.AddPersistentListener(bFirst.button.onClick, manager.First);
        UnityEventTools.AddPersistentListener(bEnd.button.onClick, manager.FinishTraining);
        UnityEventTools.AddPersistentListener(bRestart.button.onClick, manager.Restart);

        EditorUtility.SetDirty(manager);
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Plie ton avion : scène créée. Étape suivante : poke sur les 2 Canvas et grab sur les 3 poignées (voir GUIDE-UNITY.md).");
    }

    // ---------- Aides ----------

    static bool CheckTmp()
    {
        TMP_FontAsset font = null;
        try { font = TMP_Settings.defaultFontAsset; } catch { }
        if (font != null) return true;
        EditorUtility.DisplayDialog("TextMeshPro manquant",
            "Importe d'abord les ressources TextMeshPro :\nWindow > TextMeshPro > Import TMP Essential Resources\npuis relance ce menu.", "OK");
        return false;
    }

    static void AddKinematicBody(GameObject go)
    {
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    static Mats CreateMaterials()
    {
        string folder = Root + "/Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Materials");
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        return new Mats
        {
            front = Mat(folder, "M_PaperFront", lit, new Color(0.98f, 0.98f, 0.96f)),
            back = Mat(folder, "M_PaperBack", lit, new Color(0.81f, 0.88f, 1f)),
            moving = Mat(folder, "M_PaperMoving", lit, new Color(0.56f, 0.76f, 1f)),
            edge = Mat(folder, "M_PaperEdge", unlit, new Color(0.25f, 0.44f, 0.85f)),
            line = Mat(folder, "M_Line", unlit, Color.white),
            handle = Mat(folder, "M_Handle", unlit, new Color(1f, 0.55f, 0.15f)),
        };
    }

    static Material Mat(string folder, string name, Shader shader, Color color)
    {
        string path = folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(shader) { color = color };
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    class Panel { public GameObject root; public RectTransform content; }

    // Racine déplaçable (Rigidbody + poignée) + Canvas World Space avec fond et mise en page verticale.
    static Panel CreatePanel(string name, Transform parent, float width, float height, float scale, Material handleMat)
    {
        var rootGo = new GameObject(name);
        rootGo.transform.SetParent(parent, false);
        AddKinematicBody(rootGo);

        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(rootGo.transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var rt = (RectTransform)canvasGo.transform;
        rt.sizeDelta = new Vector2(width, height);
        rt.localScale = Vector3.one * scale;
        var bg = canvasGo.AddComponent<Image>();
        bg.color = PanelBg;
        Round(bg);
        var layout = canvasGo.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(30, 30, 28, 28);
        layout.spacing = 14;
        layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

        // poignée au-dessus du panneau : pincer pour déplacer, pincer à deux mains pour agrandir
        var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        handle.name = "Handle (pincer pour déplacer)";
        handle.transform.SetParent(rootGo.transform, false);
        handle.transform.localPosition = new Vector3(0f, height * scale / 2f + 0.03f, 0f);
        handle.transform.localScale = new Vector3(width * scale * 0.45f, 0.02f, 0.015f);
        handle.GetComponent<Renderer>().sharedMaterial = handleMat;

        return new Panel { root = rootGo, content = rt };
    }

    static void Round(Image img)
    {
        if (round == null) return;
        img.sprite = round;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 0.25f;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, bool bold = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        if (bold) t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform Group(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var l = go.AddComponent<VerticalLayoutGroup>();
        l.spacing = 14;
        l.childControlWidth = true; l.childControlHeight = true;
        l.childForceExpandWidth = true; l.childForceExpandHeight = false;
        return (RectTransform)go.transform;
    }

    static RectTransform Row(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var l = go.AddComponent<HorizontalLayoutGroup>();
        l.spacing = 12;
        l.childControlWidth = true; l.childControlHeight = true;
        l.childForceExpandWidth = true; l.childForceExpandHeight = false;
        return (RectTransform)go.transform;
    }

    class Btn { public Button button; public TextMeshProUGUI label; }

    static Btn Button(Transform parent, string name, string label, Color color, float height, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        Round(img);
        var b = go.AddComponent<Button>();
        b.targetGraphic = img;
        var le = go.AddComponent<LayoutElement>();
        le.minHeight = height; le.preferredHeight = height; le.flexibleWidth = 1;

        var t = Text(go.transform, "Label", label, fontSize, Color.white, true);
        t.alignment = TextAlignmentOptions.Center;
        var rt = t.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return new Btn { button = b, label = t };
    }

    static Image ProgressBar(Transform parent)
    {
        var bgGo = new GameObject("Progress", typeof(RectTransform));
        bgGo.transform.SetParent(parent, false);
        var bg = bgGo.AddComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.12f);
        var le = bgGo.AddComponent<LayoutElement>();
        le.minHeight = 14; le.preferredHeight = 14;

        var fillGo = new GameObject("Fill", typeof(RectTransform));
        fillGo.transform.SetParent(bgGo.transform, false);
        var fill = fillGo.AddComponent<Image>();
        fill.color = Accent;
        var rt = (RectTransform)fillGo.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(0f, 1f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return fill;
    }

    static StepManager.StepRow StepRow(Transform parent, int index)
    {
        var go = new GameObject("Step" + (index + 1), typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var bg = go.AddComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.04f);
        Round(bg);
        var l = go.AddComponent<HorizontalLayoutGroup>();
        l.padding = new RectOffset(14, 14, 8, 8);
        l.spacing = 16;
        l.childAlignment = TextAnchor.MiddleLeft;
        l.childControlWidth = true; l.childControlHeight = true;
        l.childForceExpandWidth = false; l.childForceExpandHeight = false;
        go.AddComponent<LayoutElement>().minHeight = 56;

        var box = new GameObject("Box", typeof(RectTransform));
        box.transform.SetParent(go.transform, false);
        var boxImg = box.AddComponent<Image>();
        boxImg.color = new Color(Mute.r, Mute.g, Mute.b, 0.5f);
        var boxLe = box.AddComponent<LayoutElement>();
        boxLe.minWidth = boxLe.preferredWidth = 30;
        boxLe.minHeight = boxLe.preferredHeight = 30;

        var check = new GameObject("Check", typeof(RectTransform));
        check.transform.SetParent(box.transform, false);
        var checkImg = check.AddComponent<Image>();
        checkImg.color = Ok;
        var crt = (RectTransform)check.transform;
        crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(4, 4); crt.offsetMax = new Vector2(-4, -4);
        check.SetActive(false);

        string txt = index < FoldingData.StepCount ? $"{index + 1}. {FoldingData.Titles[index]}" : "Fin";
        var label = Text(go.transform, "Label", txt, 28, Mute);
        label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        return new StepManager.StepRow { label = label, check = check, background = bg };
    }
}
