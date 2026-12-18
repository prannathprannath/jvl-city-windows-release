using UnityEngine;
using UnityEngine.UI;

namespace ViceCity
{
    public class ViceHUDManager : MonoBehaviour
    {
        public static ViceHUDManager Instance { get; private set; }

        public RenderTexture MinimapTexture;

        private Font _uiFont;
        private Text _cashText;
        private Text _weaponText;
        private Text _wantedText;
        private Text _npcCountText;
        private Text _regionText;
        private Image _hpFill;
        private Image _armorFill;

        private Text _missionTitleText;
        private Text _missionObjText;
        private Text _timerText;
        private Text _gpsText;

        private GameObject _dialogueBox;
        private Text _dialogueText;
        private float _dialogueTimer;

        private Text _promptText;
        private GameObject _splashPanel;
        private Text _splashText;
        private float _splashTimer;

        private GameObject _controlsPanel;
        private bool _controlsVisible = true;
        private GameObject _pausePanel;
        private GameObject _missionMenuPanel;

        private GameObject _interiorPanel;
        private Text _interiorTitle;
        private Text _interiorBody;

        private void Awake()
        {
            Instance = this;
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null)
            {
                _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
            }
        }

        private void Start()
        {
            BuildCanvasHUD();
        }

        private void BuildCanvasHUD()
        {
            GameObject canvasGo = new GameObject("ViceCityHUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            Color neonPink = new Color(1f, 0.18f, 0.60f, 1f);
            Color neonCyan = new Color(0.05f, 0.92f, 1f, 1f);
            Color gold = new Color(1f, 0.84f, 0.28f, 1f);
            Color darkBg = new Color(0.06f, 0.04f, 0.12f, 0.78f);

            // TOP-RIGHT STATS CLUSTER
            RectTransform tr = CreatePanel(canvasGo.transform, "TopRightStats", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(390, 235), darkBg);
            _cashText = CreateText(tr, "Cash", "$00001200", 34, gold, TextAnchor.UpperRight, new Vector2(-15, -10), new Vector2(360, 42), true);
            _wantedText = CreateText(tr, "Wanted", "★★★★★", 28, new Color(0.4f, 0.4f, 0.5f), TextAnchor.UpperRight, new Vector2(-15, -52), new Vector2(360, 36), true);

            CreateText(tr, "HPLabel", "HP", 18, neonPink, TextAnchor.MiddleLeft, new Vector2(15, -98), new Vector2(60, 24), true);
            _hpFill = CreateBar(tr, "HPBar", new Vector2(75, -100), new Vector2(295, 18), neonPink);

            CreateText(tr, "ArmorLabel", "ARM", 18, neonCyan, TextAnchor.MiddleLeft, new Vector2(15, -128), new Vector2(60, 24), true);
            _armorFill = CreateBar(tr, "ArmorBar", new Vector2(75, -130), new Vector2(295, 18), neonCyan);

            _weaponText = CreateText(tr, "Weapon", "[2] PISTOL | GRENADES: 3", 19, Color.white, TextAnchor.MiddleRight, new Vector2(-15, -162), new Vector2(360, 28), true);
            _npcCountText = CreateText(tr, "NPCBadge", "CITY CROWD: 10,000 NPCs", 17, neonCyan, TextAnchor.MiddleRight, new Vector2(-15, -195), new Vector2(360, 26), true);

            // TOP-CENTER MISSION BANNER + GPS
            RectTransform tc = CreatePanel(canvasGo.transform, "MissionBanner", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(720, 128), darkBg);
            _missionTitleText = CreateText(tc, "MTitle", "VICE CITY 86", 22, neonPink, TextAnchor.UpperCenter, new Vector2(0, -8), new Vector2(700, 30), true);
            _missionObjText = CreateText(tc, "MObj", "Objective", 20, Color.white, TextAnchor.UpperCenter, new Vector2(0, -40), new Vector2(700, 32), true);
            _gpsText = CreateText(tc, "MGPS", "GPS: --", 19, gold, TextAnchor.LowerLeft, new Vector2(20, 10), new Vector2(460, 28), true);
            _timerText = CreateText(tc, "MTimer", "", 26, neonCyan, TextAnchor.LowerRight, new Vector2(-20, 8), new Vector2(200, 34), true);

            // TOP-LEFT CONTROLS HELP CARD ([H] TOGGLE)
            _controlsPanel = CreatePanel(canvasGo.transform, "ControlsCard", new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(355, 290), darkBg).gameObject;
            CreateText(_controlsPanel.transform, "CtrlHead", "CONTROLS ([H] HIDE)", 19, neonCyan, TextAnchor.UpperLeft, new Vector2(14, -10), new Vector2(330, 28), true);
            string ctrlBody =
                "WASD: Move / Drive\n" +
                "Shift: Sprint / Car Nitro\n" +
                "Space: Jump / Handbrake\n" +
                "Mouse / LMB: Aim & Shoot\n" +
                "Z: PUNCH   |   X: KICK\n" +
                "G: Throw Frag Grenade\n" +
                "1-5: Fists/Pistol/SMG/Shotgun/AR\n" +
                "F: Enter/Exit Vehicle\n" +
                "E: Use Home / Breach Bank Vault\n" +
                "M: Mission Menu  |  R: Radio/Rob";
            CreateText(_controlsPanel.transform, "CtrlBody", ctrlBody, 16, new Color(0.92f, 0.94f, 0.98f), TextAnchor.UpperLeft, new Vector2(14, -40), new Vector2(330, 240), false);

            // BOTTOM-LEFT RADAR MINIMAP + REGION NAME
            RectTransform bl = CreatePanel(canvasGo.transform, "MinimapFrame", new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 20), new Vector2(250, 285), neonPink);
            GameObject mapImgGo = new GameObject("MinimapRaw");
            mapImgGo.transform.SetParent(bl, false);
            RawImage raw = mapImgGo.AddComponent<RawImage>();
            raw.texture = MinimapTexture;
            RectTransform rawRt = raw.GetComponent<RectTransform>();
            rawRt.anchorMin = new Vector2(0, 0);
            rawRt.anchorMax = new Vector2(1, 1);
            rawRt.offsetMin = new Vector2(5, 36);
            rawRt.offsetMax = new Vector2(-5, -5);

            _regionText = CreateText(bl, "RegionLabel", "DOWNTOWN METROPOLIS", 16, Color.white, TextAnchor.LowerCenter, new Vector2(0, 7), new Vector2(240, 26), true);

            // BOTTOM-RIGHT DEDICATED PUNCH / KICK / GRENADE / MISSION BUTTONS
            RectTransform br = CreatePanel(canvasGo.transform, "ActionButtons", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 20), new Vector2(440, 86), darkBg);
            CreateButton(br, "BtnPunch", "PUNCH [Z]", new Vector2(-162, 0), new Vector2(100, 62), neonPink, () => TommyPlayerController.Instance?.PerformPunch());
            CreateButton(br, "BtnKick", "KICK [X]", new Vector2(-54, 0), new Vector2(100, 62), new Color(1f, 0.45f, 0.12f), () => TommyPlayerController.Instance?.PerformKick());
            CreateButton(br, "BtnGrenade", "BOMB [G]", new Vector2(54, 0), new Vector2(100, 62), gold, () => TommyPlayerController.Instance?.ThrowGrenade());
            CreateButton(br, "BtnMissions", "MISSIONS [M]", new Vector2(162, 0), new Vector2(102, 62), neonCyan, ToggleMissionMenu);

            // BOTTOM-CENTER PROMPT & DIALOGUE
            _promptText = CreateText(canvasGo.transform, "ContextPrompt", "", 22, gold, TextAnchor.LowerCenter, new Vector2(0, 145), new Vector2(900, 36), true);
            _promptText.rectTransform.anchorMin = new Vector2(0.5f, 0);
            _promptText.rectTransform.anchorMax = new Vector2(0.5f, 0);

            _dialogueBox = CreatePanel(canvasGo.transform, "DialogueBox", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 25), new Vector2(880, 96), darkBg).gameObject;
            _dialogueText = CreateText(_dialogueBox.transform, "DlgText", "", 21, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(850, 84), true);
            _dialogueBox.SetActive(false);

            // CENTER CROSSHAIR DOT
            RectTransform cross = CreatePanel(canvasGo.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6), neonCyan);
            cross.pivot = new Vector2(0.5f, 0.5f);

            // INTERIOR CONTEXT PANEL (Gun Shop / Supermarket / Home / Bank)
            _interiorPanel = CreatePanel(canvasGo.transform, "InteriorPanel", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(365, 240), darkBg).gameObject;
            _interiorTitle = CreateText(_interiorPanel.transform, "IntTitle", "INTERIOR", 21, gold, TextAnchor.UpperLeft, new Vector2(14, -10), new Vector2(335, 30), true);
            _interiorBody = CreateText(_interiorPanel.transform, "IntBody", "", 17, Color.white, TextAnchor.UpperLeft, new Vector2(14, -44), new Vector2(335, 185), false);
            _interiorPanel.SetActive(false);

            // CENTER SPLASH (MISSION PASSED / WASTED / BUSTED)
            _splashPanel = CreatePanel(canvasGo.transform, "SplashPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 210), new Color(0.05f, 0.02f, 0.1f, 0.85f)).gameObject;
            _splashText = CreateText(_splashPanel.transform, "SplashText", "", 48, gold, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(860, 190), true);
            _splashPanel.SetActive(false);

            // MISSION SELECT MENU [M]
            _missionMenuPanel = CreatePanel(canvasGo.transform, "MissionSelectMenu", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 520), new Color(0.06f, 0.04f, 0.14f, 0.94f)).gameObject;
            CreateText(_missionMenuPanel.transform, "MMTitle", "VICE CITY MISSIONS — SELECT TO PLAY", 26, neonPink, TextAnchor.UpperCenter, new Vector2(0, -16), new Vector2(640, 38), true);
            if (MissionManager.Instance != null)
            {
                string[] list = MissionManager.Instance.GetMissionList();
                for (int i = 0; i < list.Length; i++)
                {
                    int idx = i;
                    CreateButton(_missionMenuPanel.transform, $"MButton_{i}", list[i], new Vector2(0, 175 - i * 56), new Vector2(600, 44), i == 1 || i == 2 ? gold : neonCyan, () =>
                    {
                        MissionManager.Instance.LaunchMissionDirect(idx);
                        ToggleMissionMenu();
                    });
                }
            }
            CreateButton(_missionMenuPanel.transform, "MMClose", "CLOSE [M]", new Vector2(0, -225), new Vector2(220, 42), neonPink, ToggleMissionMenu);
            _missionMenuPanel.SetActive(false);

            // PAUSE PANEL
            _pausePanel = CreatePanel(canvasGo.transform, "PausePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 220), new Color(0.05f, 0.03f, 0.1f, 0.92f)).gameObject;
            CreateText(_pausePanel.transform, "PauseTxt", "GAME PAUSED\n\nPress [ESC] to Resume", 28, neonCyan, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(390, 180), true);
            _pausePanel.SetActive(false);
        }

        public void ToggleMissionMenu()
        {
            if (_missionMenuPanel == null) return;
            bool next = !_missionMenuPanel.activeSelf;
            _missionMenuPanel.SetActive(next);
            if (ViceCameraController.Instance != null)
            {
                ViceCameraController.Instance.LockCursor(!next);
            }
        }

        public void SetPauseVisible(bool paused)
        {
            if (_pausePanel != null) _pausePanel.SetActive(paused);
        }

        public void ShowDialogue(string text, float duration)
        {
            if (_dialogueBox == null || _dialogueText == null) return;
            _dialogueText.text = text;
            _dialogueBox.SetActive(true);
            _dialogueTimer = duration;
        }

        public void ShowSplash(string text, Color col, float duration)
        {
            if (_splashPanel == null || _splashText == null) return;
            _splashText.text = text;
            _splashText.color = col;
            _splashPanel.SetActive(true);
            _splashTimer = duration;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H) && _controlsPanel != null)
            {
                _controlsVisible = !_controlsVisible;
                _controlsPanel.SetActive(_controlsVisible);
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                ToggleMissionMenu();
            }

            if (_dialogueTimer > 0f)
            {
                _dialogueTimer -= Time.deltaTime;
                if (_dialogueTimer <= 0f && _dialogueBox != null) _dialogueBox.SetActive(false);
            }

            if (_splashTimer > 0f)
            {
                _splashTimer -= Time.deltaTime;
                if (_splashTimer <= 0f && _splashPanel != null) _splashPanel.SetActive(false);
            }

            RefreshStatsHUD();
            RefreshInteriorHUD();
        }

        private void RefreshStatsHUD()
        {
            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null) return;

            _cashText.text = $"${player.Cash:D8}";
            _hpFill.fillAmount = Mathf.Clamp01(player.Damageable.Health / player.Damageable.MaxHealth);
            _armorFill.fillAmount = Mathf.Clamp01(player.Damageable.Armor / player.Damageable.MaxArmor);

            string wName = player.ActiveWeapon switch
            {
                PlayerWeaponType.Fists => "[1] FISTS",
                PlayerWeaponType.Pistol => "[2] PISTOL",
                PlayerWeaponType.SMG => $"[3] SMG ({(player.InfiniteSMGUnlocked ? "INF" : player.SMGAmmo.ToString())})",
                PlayerWeaponType.Shotgun => $"[4] SHOTGUN ({player.ShotgunAmmo})",
                PlayerWeaponType.AssaultRifle => $"[5] M16 RIFLE ({player.RifleAmmo})",
                _ => "FISTS"
            };
            _weaponText.text = $"{wName}  |  BOMB [G]: {player.FragGrenades}";

            int stars = WantedSystem.Instance != null ? WantedSystem.Instance.WantedStars : 0;
            _wantedText.text = stars > 0 ? new string('★', stars) + new string('☆', 5 - stars) : "☆☆☆☆☆";
            _wantedText.color = stars > 0 ? new Color(1f, 0.82f, 0.2f) : new Color(0.42f, 0.42f, 0.55f);

            if (MegaCrowdManager.Instance != null)
            {
                _npcCountText.text = $"WORLD CROWD: {MegaCrowdManager.Instance.AliveCount:N0} NPCs";
            }

            // Region detection
            Vector3 p = player.transform.position;
            if (EnterableBuildingZone.CurrentPlayerBuilding != null)
            {
                _regionText.text = $"IN: {EnterableBuildingZone.CurrentPlayerBuilding.DisplayName.ToUpper()}";
            }
            else if (p.x < -490f || p.y > 10f)
            {
                _regionText.text = "VICE RIDGE MOUNTAINS";
            }
            else if (p.x < -340f)
            {
                _regionText.text = "EMERALD PINE FOREST";
            }
            else if (p.x > 340f)
            {
                _regionText.text = "OCEAN DRIVE & VICE BEACH";
            }
            else
            {
                _regionText.text = "DOWNTOWN METROPOLIS";
            }

            // Context prompt
            if (player.CurrentVehicle != null)
            {
                string radioState = (ViceAudioSynthesizer.Instance != null && ViceAudioSynthesizer.Instance.IsRadioEnabled) ? "ON" : "OFF";
                _promptText.text = $"DRIVING {player.CurrentVehicle.VehicleName.ToUpper()} | [F] Exit | [Shift] Nitro | [R] Vice FM ({radioState})";
            }
            else if (player.NearbyVehicle != null)
            {
                _promptText.text = $"Press [F] to Enter {player.NearbyVehicle.VehicleName}";
            }
            else
            {
                _promptText.text = "";
            }

            // Mission banner + GPS
            MissionManager mm = MissionManager.Instance;
            if (mm != null)
            {
                _missionTitleText.text = mm.ActiveMissionTitle;
                _missionObjText.text = mm.ActiveObjectiveText;
                _timerText.text = mm.HasTimer ? $"{Mathf.CeilToInt(mm.MissionTimer)}s" : "";

                if (mm.HasObjectiveTarget)
                {
                    Vector3 delta = mm.CurrentObjectivePos - player.transform.position;
                    delta.y = 0f;
                    float dist = delta.magnitude;
                    string compass = GetCompassDirection(delta);
                    _gpsText.text = $"GPS TARGET: {Mathf.RoundToInt(dist)}m ({compass})";
                }
                else
                {
                    _gpsText.text = "GPS: FREE ROAM / ACTIVE COMBAT";
                }
            }
        }

        private void RefreshInteriorHUD()
        {
            if (_interiorPanel == null) return;
            EnterableBuildingZone b = EnterableBuildingZone.CurrentPlayerBuilding;
            if (b == null)
            {
                if (_interiorPanel.activeSelf) _interiorPanel.SetActive(false);
                return;
            }

            _interiorPanel.SetActive(true);
            _interiorTitle.text = b.DisplayName.ToUpper();
            switch (b.Kind)
            {
                case BuildingKind.GunShop:
                    _interiorBody.text =
                        "[F1] Vice SMG + 150 Ammo — $350\n" +
                        "[F2] Combat Shotgun (48) — $600\n" +
                        "[F3] M16 Assault Rifle (180) — $850\n" +
                        "[F4] Heavy Kevlar Armor — $200\n" +
                        "[F5] 3 Frag Grenades — $300";
                    break;
                case BuildingKind.Supermarket:
                    _interiorBody.text =
                        "[F1] Vice Soda (+40 HP) — $40\n" +
                        "[F2] Miami Pizza (100 HP) — $90\n" +
                        "[F3] Espresso Speed Boost — $120\n\n" +
                        "[R] ROB CASH REGISTER (+$450)";
                    break;
                case BuildingKind.TommyHome:
                    _interiorBody.text =
                        "Tommy's Starfish Villa\n\n" +
                        "[E] Rest & Heal Full HP\n" +
                        "    + Save Home Respawn\n" +
                        "    + Spawn Fresh Vice Cheetah";
                    break;
                case BuildingKind.Bank:
                    _interiorBody.text = b.IsVaultBreached
                        ? "STEEL VAULT IS OPEN!\nWalk inside the vault behind the\ndoorway to collect Gold Loot!"
                        : "VICE NATIONAL BANK\n\nWalk to the Steel Vault Door\nat the back and press [E]\nto plant a Breach Charge!";
                    break;
            }
        }

        private string GetCompassDirection(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1f) return "HERE";
            float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (angle < 0) angle += 360f;
            if (angle < 22.5f || angle >= 337.5f) return "N";
            if (angle < 67.5f) return "NE";
            if (angle < 112.5f) return "E";
            if (angle < 157.5f) return "SE";
            if (angle < 202.5f) return "S";
            if (angle < 247.5f) return "SW";
            if (angle < 292.5f) return "W";
            return "NW";
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, Color col, TextAnchor align, Vector2 pos, Vector2 size, bool bold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.color = col;
            txt.alignment = align;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform rt = txt.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(align == TextAnchor.UpperRight || align == TextAnchor.MiddleRight || align == TextAnchor.LowerRight ? 1 : (align == TextAnchor.UpperCenter || align == TextAnchor.MiddleCenter || align == TextAnchor.LowerCenter ? 0.5f : 0),
                                      align == TextAnchor.LowerLeft || align == TextAnchor.LowerCenter || align == TextAnchor.LowerRight ? 0 : (align == TextAnchor.MiddleLeft || align == TextAnchor.MiddleCenter || align == TextAnchor.MiddleRight ? 0.5f : 1));
            rt.anchorMax = rt.anchorMin;
            rt.pivot = rt.anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private Image CreateBar(Transform parent, string name, Vector2 pos, Vector2 size, Color fillCol)
        {
            RectTransform bg = CreatePanel(parent, name + "_BG", new Vector2(0, 1), new Vector2(0, 1), pos, size, new Color(0f, 0f, 0f, 0.65f));
            GameObject fillGo = new GameObject(name + "_Fill");
            fillGo.transform.SetParent(bg, false);
            Image fill = fillGo.AddComponent<Image>();
            fill.color = fillCol;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            RectTransform rt = fill.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2, 2);
            rt.offsetMax = new Vector2(-2, -2);
            return fill;
        }

        private void CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgCol, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text t = CreateText(go.transform, "Lbl", label, 16, Color.black, TextAnchor.MiddleCenter, Vector2.zero, size - new Vector2(6, 4), true);
            Outline ol = t.GetComponent<Outline>();
            if (ol != null) ol.effectColor = new Color(1f, 1f, 1f, 0.35f);
        }
    }
}
