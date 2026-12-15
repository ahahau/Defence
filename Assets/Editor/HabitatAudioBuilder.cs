using System;
using System.Collections.Generic;
using Code.Audio;
using Code.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 채집 던전 소리 · 음악 표를 채운다(2026-12-15 사용자 "에셋 적용" → 우선 1 · 던전 묶음 · 출처 한 줄).
/// 곡 · 소리는 파일 이름과 빠르기로만 골랐다(들어 보지 않음). 표에서 바꿔 끼우면 된다.
/// 쓰는 파일의 가져오기 설정만 바꾸고(음악은 스트리밍, 소리는 메모리에 풀어 둠), 타이틀 설정 창에 출처 한 줄을 놓는다.
/// 여러 번 돌려도 같은 결과다.
/// </summary>
public static class HabitatAudioBuilder
{
    private const string SfxCatalogPath = "Assets/07.SO/Audio/GameSfxCatalog.asset";
    private const string MusicCatalogPath = "Assets/07.SO/Audio/GameMusicCatalog.asset";
    private const string Ui = "Assets/06.Sounds/Cyberleaf - Modern UI SFX/";
    private const string Jukebox = "Assets/06.Sounds/Cyberleaf Music - The 16-bit Jukebox/";
    private const string Dungeon = Jukebox + "Amigatrack-SwordsAndDungeons/";
    private const string TitleScenePath = "Assets/00.Scenes/Start.unity";
    private const string FontPath = "Assets/08.Fonts/x10y12pxDenkiChipHangul SDF.asset";

    /// <summary>타이틀 설정 창에 보이는 출처(음악 팩 무료 판은 출처 표기가 조건).</summary>
    public const string Credit = "음악 · 효과음\nAndrea Baroni (Cyberleaf Studio)";

    private struct Sfx
    {
        public GameSfxCue Cue;
        public string[] Files;
        public float Volume;
        public float MinInterval;
        public float PitchJitter;

        public Sfx(GameSfxCue cue, float volume, float minInterval, float pitchJitter, params string[] files)
        {
            Cue = cue;
            Files = files;
            Volume = volume;
            MinInterval = minInterval;
            PitchJitter = pitchJitter;
        }
    }

    private static readonly Sfx[] SfxTable =
    {
        new Sfx(GameSfxCue.UiClick, 0.45f, 0.03f, 0.04f, Ui + "Buttons/ClickyButton1a.wav", Ui + "Buttons/ClickyButton1b.wav"),
        new Sfx(GameSfxCue.UiConfirm, 0.55f, 0.05f, 0f, Ui + "Buttons/SnappyButton1.wav"),
        new Sfx(GameSfxCue.UiOpen, 0.45f, 0.08f, 0f, Ui + "SlidesAndTransitions/OpenOrEnable1.wav"),
        new Sfx(GameSfxCue.UiClose, 0.45f, 0.08f, 0f, Ui + "SlidesAndTransitions/CloseOrDisable1.wav"),
        new Sfx(GameSfxCue.UiFail, 0.5f, 0.15f, 0f, Ui + "AlertsAndNotifications/Error1.wav"),
        new Sfx(GameSfxCue.UiReward, 0.5f, 0.1f, 0f, Ui + "AlertsAndNotifications/Success1.wav"),
        new Sfx(GameSfxCue.BuildInstall, 0.55f, 0.08f, 0.03f, Ui + "AlertsAndNotifications/Popup2.wav"),
        new Sfx(GameSfxCue.UnitPlace, 0.55f, 0.08f, 0.03f, Ui + "AlertsAndNotifications/Popup1.wav"),
        new Sfx(GameSfxCue.GradeUp, 0.6f, 0.5f, 0f, Ui + "AlertsAndNotifications/Success12a.wav"),
        new Sfx(GameSfxCue.GoalDone, 0.65f, 0.5f, 0f, Ui + "AlertsAndNotifications/Success10.wav"),
        new Sfx(GameSfxCue.Evolve, 0.55f, 0.3f, 0f, Ui + "AlertsAndNotifications/Success7a.wav"),
        new Sfx(GameSfxCue.ChallengeWon, 0.6f, 1f, 0f, Jukebox + "Stingers/Stinger-Victory[Amigatrack].wav"),
        new Sfx(GameSfxCue.ChallengeLost, 0.6f, 1f, 0f, Jukebox + "Stingers/Stinger-GameOver[Amigatrack].wav"),
        new Sfx(GameSfxCue.FacilityUpgrade, 0.55f, 0.1f, 0f, Ui + "AlertsAndNotifications/Success3.wav"),
        new Sfx(GameSfxCue.CallGuests, 0.55f, 0.3f, 0f, Ui + "AlertsAndNotifications/GenericNotification1.wav"),
        new Sfx(GameSfxCue.OpenNode, 0.6f, 0.3f, 0f, Ui + "SlidesAndTransitions/Maximize1.wav"),
        // 우선 2(2026-12-15 "네, 넣어 줘"). 옮기기 · 장식은 작게.
        new Sfx(GameSfxCue.WorkerMove, 0.35f, 0.08f, 0.03f, Ui + "AlertsAndNotifications/Popup1.wav"),
        new Sfx(GameSfxCue.WorkerLevelUp, 0.5f, 0.1f, 0f, Ui + "AlertsAndNotifications/Success5.wav"),
        new Sfx(GameSfxCue.DecorationPlace, 0.4f, 0.08f, 0.03f, Ui + "AlertsAndNotifications/Popup3.wav"),
        new Sfx(GameSfxCue.DecorationRemove, 0.4f, 0.08f, 0f, Ui + "SlidesAndTransitions/LittleSwoosh1a.wav"),
        new Sfx(GameSfxCue.FacilityMove, 0.45f, 0.1f, 0f, Ui + "SlidesAndTransitions/SwooshSlide1a.wav"),
        new Sfx(GameSfxCue.FacilityRemove, 0.5f, 0.1f, 0f, Ui + "SlidesAndTransitions/Minimize1.wav"),
        new Sfx(GameSfxCue.ChallengeStepWon, 0.5f, 0.3f, 0f, Ui + "AlertsAndNotifications/Success2.wav"),
        new Sfx(GameSfxCue.RegularArrived, 0.45f, 0.5f, 0f, Ui + "AlertsAndNotifications/GenericNotification3.wav"),
        // 자주 나는 만족 · 대결은 아주 작게(2026-12-15 사용자 "화면 안 것만 · 간격 제한"). 대결 2초 간격은 HabitatSoundCues가 이김 · 짐을 합쳐 지킨다.
        new Sfx(GameSfxCue.GuestSatisfied, 0.2f, 1f, 0.05f, Ui + "AlertsAndNotifications/Popup4a.wav"),
        new Sfx(GameSfxCue.DuelWon, 0.25f, 2f, 0.05f, Ui + "Buttons/ClickyButton5a.wav"),
        new Sfx(GameSfxCue.DuelLost, 0.25f, 2f, 0f, Ui + "SlidesAndTransitions/Minimize2.wav"),
        // 배속은 올릴 때 올라가는 소리, 1배로 돌아올 때 내려가는 소리(2026-12-15 사용자 "다르게").
        new Sfx(GameSfxCue.SpeedUp, 0.4f, 0.1f, 0f, Ui + "SlidesAndTransitions/Maximize2.wav"),
        new Sfx(GameSfxCue.SpeedDown, 0.4f, 0.1f, 0f, Ui + "SlidesAndTransitions/Minimize3.wav"),
        // 주인 레벨 오름은 등급 오름(Success12a)과 같은 계열의 다른 소리(2026-12-15 사용자 "알림 한 줄 + 소리").
        new Sfx(GameSfxCue.OwnerLevelUp, 0.6f, 0.5f, 0f, Ui + "AlertsAndNotifications/Success12b.wav"),
    };

    [MenuItem("Tools/Dungeon Keeper/Apply Habitat Audio")]
    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("컴파일 완료 후 편집 모드에서 실행하세요");

        int sfx = FillSfx();
        int music = FillMusic();
        PlaceCredit();
        AssetDatabase.SaveAssets();
        return $"효과음 {sfx}개 · 음악 {music}곡 · 출처 한 줄";
    }

    private static int FillSfx()
    {
        GameSfxCatalogSO catalog = AssetDatabase.LoadAssetAtPath<GameSfxCatalogSO>(SfxCatalogPath);
        if (catalog == null) throw new InvalidOperationException("효과음 표가 없습니다");

        SerializedObject so = new SerializedObject(catalog);
        SerializedProperty entries = so.FindProperty("entries");
        int clips = 0;
        foreach (Sfx row in SfxTable)
        {
            SerializedProperty entry = FindOrAdd(entries, "<Cue>k__BackingField", (int)row.Cue);
            SerializedProperty variants = entry.FindPropertyRelative("<Variants>k__BackingField");
            variants.arraySize = row.Files.Length;
            for (int i = 0; i < row.Files.Length; i++)
            {
                variants.GetArrayElementAtIndex(i).objectReferenceValue = LoadClip(row.Files[i], false);
                clips++;
            }
            entry.FindPropertyRelative("<Volume>k__BackingField").floatValue = row.Volume;
            entry.FindPropertyRelative("<MinInterval>k__BackingField").floatValue = row.MinInterval;
            entry.FindPropertyRelative("<PitchJitter>k__BackingField").floatValue = row.PitchJitter;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
        return clips;
    }

    private static int FillMusic()
    {
        GameMusicCatalogSO catalog = AssetDatabase.LoadAssetAtPath<GameMusicCatalogSO>(MusicCatalogPath);
        if (catalog == null) throw new InvalidOperationException("음악 표가 없습니다");

        SerializedObject so = new SerializedObject(catalog);
        SerializedProperty entries = so.FindProperty("entries");
        SetMusic(entries, MusicCue.Title, 0.5f, Dungeon + "TheDarkForest(loop)(90).wav");
        // 운영 바탕곡 셋을 돌려 듣는다(2026-12-15 사용자 "던전 묶음").
        SetMusic(entries, MusicCue.Management, 0.45f, Dungeon + "CavesOfWonderAndDeath(loop)(96).wav", Dungeon + "IntoTheLair(loop)(100).wav", Dungeon + "TombsOfTheAncientGraveyard(75)(loop).wav");
        SetMusic(entries, MusicCue.Boss, 0.5f, Dungeon + "BossFight(loop)(155).wav");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
        return 5;
    }

    private static void SetMusic(SerializedProperty entries, MusicCue cue, float volume, string clip, params string[] alternates)
    {
        SerializedProperty entry = FindOrAdd(entries, "<Cue>k__BackingField", (int)cue);
        entry.FindPropertyRelative("<Clip>k__BackingField").objectReferenceValue = LoadClip(clip, true);
        entry.FindPropertyRelative("<Volume>k__BackingField").floatValue = volume;
        SerializedProperty list = entry.FindPropertyRelative("<Alternates>k__BackingField");
        list.arraySize = alternates.Length;
        for (int i = 0; i < alternates.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = LoadClip(alternates[i], true);
    }

    private static SerializedProperty FindOrAdd(SerializedProperty entries, string cueField, int cue)
    {
        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative(cueField).enumValueIndex == cue || entry.FindPropertyRelative(cueField).intValue == cue) return entry;
        }

        entries.arraySize++;
        SerializedProperty added = entries.GetArrayElementAtIndex(entries.arraySize - 1);
        added.FindPropertyRelative(cueField).intValue = cue;
        return added;
    }

    /// <summary>파일을 읽고 가져오기 설정을 맞춘다. 음악은 디스크에서 흘려 읽고, 짧은 소리는 메모리에 풀어 둔다.</summary>
    private static AudioClip LoadClip(string path, bool music)
    {
        AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) throw new InvalidOperationException($"소리 파일이 없습니다: {path}");

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        AudioClipLoadType load = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        AudioCompressionFormat format = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        float quality = music ? 0.6f : 1f;
        if (settings.loadType != load || settings.compressionFormat != format || !Mathf.Approximately(settings.quality, quality) || importer.loadInBackground != music)
        {
            settings.loadType = load;
            settings.compressionFormat = format;
            settings.quality = quality;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = music;
            importer.SaveAndReimport();
        }

        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) throw new InvalidOperationException($"소리를 읽지 못했습니다: {path}");
        return clip;
    }

    /// <summary>타이틀 설정 창의 "첫 판 안내 다시 보기" 빈자리(채집 던전에서는 숨김)에 출처를 놓는다.</summary>
    private static void PlaceCredit()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) throw new InvalidOperationException("픽셀 글꼴이 없습니다");

        Scene scene = SceneManager.GetSceneByPath(TitleScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (!opened && scene.isDirty) throw new InvalidOperationException("Start 씬에 저장하지 않은 변경이 있습니다");
        if (opened) scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Additive);
        try
        {
            SettingsScreenView view = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                SettingsScreenView found = root.GetComponentInChildren<SettingsScreenView>(true);
                if (found == null) continue;
                if (view != null) throw new InvalidOperationException("설정 창이 둘입니다");
                view = found;
            }
            if (view == null) throw new InvalidOperationException("타이틀 설정 창이 없습니다");

            UiFrameButton coach = new SerializedObject(view).FindProperty("coachResetButton").objectReferenceValue as UiFrameButton;
            if (coach == null) throw new InvalidOperationException("설정 창의 안내 다시 보기 버튼이 없습니다");
            RectTransform slot = (RectTransform)coach.transform;
            Transform card = slot.parent;

            Transform existing = card.Find("Credit");
            TextMeshProUGUI credit = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
            if (credit == null) credit = UiKit.Text("Credit", card, Credit, 14f, HudPalette.TextMuted, TextAlignmentOptions.MidlineLeft);
            RectTransform rect = credit.rectTransform;
            rect.anchorMin = slot.anchorMin;
            rect.anchorMax = slot.anchorMax;
            rect.pivot = slot.pivot;
            rect.anchoredPosition = slot.anchoredPosition + new Vector2(8f, 0f);
            rect.sizeDelta = slot.sizeDelta - new Vector2(8f, 0f);
            credit.font = font;
            credit.text = Credit;
            credit.fontSize = 14f;
            credit.color = HudPalette.TextMuted;
            credit.raycastTarget = false;
            credit.textWrappingMode = TextWrappingModes.NoWrap;
            credit.overflowMode = TextOverflowModes.Ellipsis;
            EditorUtility.SetDirty(credit);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Start 씬 저장 실패");
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
