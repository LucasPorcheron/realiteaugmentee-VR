using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Le chef d'orchestre : il gère le déroulé (menu -> étapes -> fin), le chrono,
// la liste des étapes, les sons, et dit au modèle et au cadre quoi montrer.
// Les boutons des panneaux appellent ses méthodes publiques (StartTraining, Next, ...).
public class StepManager : MonoBehaviour
{
    [Serializable]
    public class StepRow
    {
        public TMP_Text label;      // « 1. Pli central »
        public GameObject check;    // coche verte (activée quand l'étape est faite)
        public Image background;    // fond de la ligne (surligné pour l'étape en cours)
    }

    [Header("Objets 3D")]
    public PaperFolder paper;
    public GuideFrame guide;
    [Tooltip("Objets cachés pendant la formation (ex. la poignée du cadre, pour ne pas le déplacer par erreur)")]
    public GameObject[] hideDuringTraining;

    [Header("Panneau du fond")]
    public TMP_Text farTitle;
    public TMP_Text farInstruction;
    public TMP_Text farTip;
    public StepRow[] rows;

    [Header("Panneau à portée de main")]
    public GameObject startGroup;
    public GameObject stepsGroup;
    public GameObject endGroup;
    public TMP_Text chronoText;
    public TMP_Text stepCounterText;
    public Image progressFill;       // Image en mode « Filled » (ou barre dont on change la largeur)
    public Button previousButton;
    public TMP_Text nextLabel;       // texte du bouton Suivant (devient « Terminer »)
    public TMP_Text endTimeText;
    public TMP_Text endDetailText;

    [Header("Sons")]
    public AudioSource audioSource;
    public AudioClip clickClip;
    public AudioClip successClip;

    [Header("Couleurs")]
    public Color rowNormal = new Color(1f, 1f, 1f, 0.04f);
    public Color rowCurrent = new Color(0.30f, 0.64f, 1f, 0.35f);
    public Color textNormal = new Color(0.72f, 0.75f, 0.80f);
    public Color textCurrent = Color.white;
    public Color textDone = new Color(0.32f, 0.83f, 0.54f);

    // Les 3 écrans du storyboard : menu de départ, étapes de pliage, fin
    enum Phase { Menu, Steps, End }
    Phase phase = Phase.Menu;
    int current = -1;                // étape affichée (0 à 4), -1 = aucune
    float chronoStart, stepEnterTime, finalTime;
    float[] stepTimes;               // temps passé sur chaque étape (affiché à la fin)

    public bool IsTraining => phase == Phase.Steps;   // lu par TableCalibrator et ControllerShortcuts

    void Start()
    {
        stepTimes = new float[FoldingData.StepCount];
        ShowMenu();
    }

    int shownSecond = -1;   // dernière seconde affichée par le chrono

    void Update()
    {
        // le texte du chrono n'est changé qu'une fois par seconde (pas à chaque image : moins de travail)
        if (phase != Phase.Steps || chronoText == null) return;
        int second = Mathf.FloorToInt(Time.time - chronoStart);
        if (second == shownSecond) return;
        shownSecond = second;
        chronoText.text = Format(second);
    }

    // ---------- Boutons ----------

    // Bouton Lancer : remet les temps à zéro, démarre le chrono, cache la poignée du cadre
    public void StartTraining()
    {
        if (phase == Phase.Steps) return;
        Play(clickClip);
        for (int i = 0; i < stepTimes.Length; i++) stepTimes[i] = 0f;
        phase = Phase.Steps;
        chronoStart = Time.time;
        shownSecond = -1;
        SetActive(hideDuringTraining, false);
        ShowGroup(stepsGroup);
        GoToStep(0);
    }

    // Bouton Suivant (à la dernière étape il devient « Terminer »)
    public void Next()
    {
        if (phase != Phase.Steps) return;
        if (current < FoldingData.StepCount - 1) { Play(clickClip); GoToStep(current + 1); }
        else FinishTraining();
    }

    public void Previous()
    {
        if (phase != Phase.Steps || current <= 0) return;
        Play(clickClip);
        GoToStep(current - 1);
    }

    public void First()
    {
        if (phase != Phase.Steps || current == 0) return;
        Play(clickClip);
        GoToStep(0);
    }

    // Bouton Fin, ou Suivant à la dernière étape : écran de fin, temps par étape, avion terminé
    public void FinishTraining()
    {
        if (phase != Phase.Steps) return;
        LeaveStep();
        phase = Phase.End;
        finalTime = Time.time - chronoStart;
        current = FoldingData.StepCount;
        Play(successClip != null ? successClip : clickClip);

        RefreshRows();
        if (farTitle) farTitle.text = "Avion terminé !";
        if (farInstruction) farInstruction.text = "Bravo, toutes les étapes sont faites. Tu peux lancer ton avion.";
        if (farTip) farTip.text = "";
        if (chronoText) chronoText.text = Format(finalTime);
        if (endTimeText) endTimeText.text = Format(finalTime);
        if (endDetailText) endDetailText.text = Detail();
        SetProgress(1f);
        ShowGroup(endGroup);
        if (guide) guide.Clear();
        if (paper) paper.ShowFinished();
    }

    public void Restart()
    {
        Play(clickClip);
        ShowMenu();
    }

    // ---------- Interne ----------

    void ShowMenu()
    {
        phase = Phase.Menu;
        current = -1;
        SetActive(hideDuringTraining, true);
        ShowGroup(startGroup);
        if (farTitle) farTitle.text = "Formation pliage";
        if (farInstruction) farInstruction.text = "Le cadre va se poser sur la table devant toi. Ensuite, pose ta feuille dedans et appuie sur Lancer.";
        if (farTip) farTip.text = "";
        if (chronoText) chronoText.text = "0:00";
        SetProgress(0f);
        RefreshRows();
        if (guide) guide.Clear();
        if (paper) paper.ShowFlat();
    }

    // Affiche l'étape i partout : textes du panneau du fond, compteur, barre de progression,
    // liste des étapes, animation du modèle et traits du cadre
    void GoToStep(int i)
    {
        if (current >= 0 && current < FoldingData.StepCount) LeaveStep();
        current = i;
        stepEnterTime = Time.time;

        if (farTitle) farTitle.text = $"Étape {i + 1} : {FoldingData.Titles[i]}";
        if (farInstruction) farInstruction.text = FoldingData.Instructions[i];
        if (farTip) farTip.text = FoldingData.Tips[i];
        if (stepCounterText) stepCounterText.text = $"Étape {i + 1} sur {FoldingData.StepCount}";
        if (nextLabel) nextLabel.text = i == FoldingData.StepCount - 1 ? "Terminer" : "Suivant";
        if (previousButton) previousButton.interactable = i > 0;
        SetProgress((float)i / FoldingData.StepCount);
        RefreshRows();

        if (paper) paper.ShowStep(i);
        if (guide) guide.ShowStep(i);
    }

    // On quitte une étape : on ajoute le temps passé dessus
    void LeaveStep()
    {
        if (current >= 0 && current < stepTimes.Length) stepTimes[current] += Time.time - stepEnterTime;
    }

    // Met à jour la liste des étapes : cochée (faite), surlignée (en cours) ou normale
    void RefreshRows()
    {
        if (rows == null) return;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            if (r == null) continue;
            bool done = phase == Phase.End || (phase == Phase.Steps && i < current);
            bool cur = phase == Phase.Steps && i == current;
            if (r.label)
            {
                r.label.text = i < FoldingData.StepCount ? $"{i + 1}. {FoldingData.Titles[i]}" : "Fin";
                r.label.color = cur ? textCurrent : done ? textDone : textNormal;
            }
            if (r.check) r.check.SetActive(done);
            if (r.background) r.background.color = cur ? rowCurrent : rowNormal;
        }
    }

    // Texte de l'écran de fin : temps de chaque étape et étape la plus longue
    string Detail()
    {
        int slowest = 0;
        var s = new System.Text.StringBuilder();
        for (int i = 0; i < stepTimes.Length; i++)
        {
            if (stepTimes[i] > stepTimes[slowest]) slowest = i;
            s.Append($"{i + 1}. {FoldingData.Titles[i]} : {Format(stepTimes[i])}\n");
        }
        s.Append($"Étape la plus longue : {FoldingData.Titles[slowest]}");
        return s.ToString();
    }

    void SetProgress(float v)
    {
        if (progressFill == null) return;
        if (progressFill.type == Image.Type.Filled) progressFill.fillAmount = v;
        else progressFill.rectTransform.anchorMax = new Vector2(v, progressFill.rectTransform.anchorMax.y);
    }

    // N'affiche qu'un seul groupe de boutons sur le panneau proche
    void ShowGroup(GameObject g)
    {
        if (startGroup) startGroup.SetActive(g == startGroup);
        if (stepsGroup) stepsGroup.SetActive(g == stepsGroup);
        if (endGroup) endGroup.SetActive(g == endGroup);
    }

    void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    static void SetActive(GameObject[] list, bool on)
    {
        if (list == null) return;
        foreach (var g in list) if (g) g.SetActive(on);
    }

    // 75 secondes -> « 1:15 »
    static string Format(float seconds)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{s / 60}:{s % 60:00}";
    }
}
