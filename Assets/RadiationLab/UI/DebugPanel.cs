using System;
using RadiationLab.Core;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace RadiationLab.UI
{
    public sealed class DebugPanel : MonoBehaviour
    {
        public ISimulationSession Session { get; set; }
        GUIStyle title, heading, label, small, button, activeButton, sliderTrack, sliderThumb;
        Texture2D panelTexture, buttonTexture, activeTexture, borderTexture, accentTexture, trackTexture;
        GUISkin skin;
        Font font;
        AudioSource buttonAudio;
        AudioClip buttonClip;
        Vector2 leftScroll, rightScroll;
        int tab, columns = 5, rows = 4;
        float probeSize = 0.6f, spacing = 1.8f;
        float scale, width, height;
        bool hidden;
        readonly Color ink = Hex("D5E0E4");
        readonly Color muted = Hex("94A8AF");
        readonly Color accent = Hex("85C8C5");

        void Awake()
        {
            buttonAudio = gameObject.AddComponent<AudioSource>();
            buttonAudio.playOnAwake = false;
            buttonAudio.spatialBlend = 0;
            buttonAudio.volume = 0.45f;
            buttonClip = Resources.Load<AudioClip>("Audio/ButtonClick");
        }

        void Update() { if (Input.GetKeyDown(KeyCode.F1)) hidden = !hidden; }

        public bool ContainsPointer(Vector2 screenPosition)
        {
            if (!isActiveAndEnabled || hidden) return false;
            GetSize();
            float x = screenPosition.x / scale, y = (Screen.height - screenPosition.y) / scale;
            return x < 280 || x > width - 280 || y < 112 || y > height - 90;
        }

        void GetSize()
        {
            scale = Mathf.Min(Screen.width / 1440f, Screen.height / 820f);
            width = Screen.width / scale; height = Screen.height / scale;
        }

        void OnGUI()
        {
            if (Session == null || hidden) return;
            if (label == null) CreateStyles();
            GUI.skin = skin;
            GetSize();
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.color = Color.white;
            Box(new Rect(0,0,width,94));
            GUI.Label(new Rect(24,16,330,38), "RADIATION / LAB", title);
            GUI.Label(new Rect(25,57,330,22), "ИНТЕРАКТИВНАЯ ЛАБОРАТОРИЯ", small);
            for (int i = 0; i < 3; i++)
                if (Button(new Rect(378+i*198,22,186,48), (i+1).ToString("00") + "   " + ScenarioCatalog.Names[i], i == Session.Scenario ? activeButton : button))
                    Session.LoadScenario(i);
            if (Button(new Rect(width-388,22,120,48), Session.Paused ? "Продолжить" : "Пауза", Session.Paused ? activeButton : button)) Session.Paused = !Session.Paused;
            if (Button(new Rect(width-254,22,112,48), "Сначала", button)) Session.LoadScenario(Session.Scenario);
            if (Button(new Rect(width-128,22,104,48), "Источник", button)) { tab = 1; Session.Select(0); }

            float panelHeight = height - 202;
            Box(new Rect(16,110,252,panelHeight));
            Box(new Rect(width-268,110,252,panelHeight));
            GUI.Label(new Rect(286,111,width-572,50), ScenarioCatalog.Descriptions[Session.Scenario], label);
            string[] tabs = { "Опыт", "Источник", "Датчики" };
            for (int i = 0; i < 3; i++)
                if (Button(new Rect(28+i*76,124,72,32),tabs[i], tab == i ? activeButton : button)) { tab = i; leftScroll = Vector2.zero; }
            float contentHeight = tab == 1 ? 1080 : tab == 0 ? 640 : 490;
            leftScroll = GUI.BeginScrollView(new Rect(28,170,228,panelHeight-74),leftScroll,new Rect(0,0,208,contentHeight));
            if (tab == 0) Experiment(); else if (tab == 1) Source(); else Probes();
            GUI.EndScrollView();
            Inspector(width-256,124,panelHeight-28);
            Footer();
            GUI.matrix = Matrix4x4.identity;
        }

        void Experiment()
        {
            float y = 0;
            Section("ХОД СИМУЛЯЦИИ",ref y);
            Session.SimulationSpeed = Slider("Скорость времени",Session.SimulationSpeed,.1f,4,ref y,"0.00×");
            GUI.Label(new Rect(0,y,208,40),"Расчёт: 120 шагов / с\nПредел: 20 000 частиц",small); y += 52;
            Section("ДОБАВИТЬ ОБЪЕКТ",ref y);
            string[] names = { "Глухой щит", "Бетонный щит", "Зеркало", "Газовый замедлитель", "Магнит", "Сфера-дозиметр", "Графитовый стержень" };
            for (int i = 0; i < names.Length; i++)
            {
                if (Button(new Rect(0,y,208,34),"+  " + names[i],button)) Session.AddBody((BodyKind)i);
                y += 42;
            }
            Section("УПРАВЛЕНИЕ",ref y);
            GUI.Label(new Rect(0,y,208,152),"ЛКМ — выбрать и двигать\nShift + ЛКМ — по высоте\nSpace — пауза\nDelete — удалить\nEsc — снять выбор\nF1 — скрыть панель\nF12 — сохранить снимок",small);
        }

        void Source()
        {
            var source = Session.ReadEmitter();
            float y = 0; GUI.changed = false;
            Section("ИЗЛУЧАТЕЛЬ",ref y);
            source.Enabled = Toggle(new Rect(0,y,208,28),source.Enabled," Источник включён"); y += 38;
            string[] modes = { "Во все стороны", "Конус", "Узкий луч" };
            for (int i = 0; i < 3; i++)
            {
                if (Button(new Rect(0,y,208,30),modes[i],(int)source.Shape == i ? activeButton : button)) { source.Shape = (BeamShape)i; GUI.changed = true; }
                y += 36;
            }
            source.Rate = Slider("Частиц / с",source.Rate,0,5000,ref y,"0");
            source.Speed = Slider("Скорость, м / с",source.Speed,.2f,30,ref y);
            source.ConeAngle = Slider("Полуугол конуса, °",source.ConeAngle,1,80,ref y);
            source.Aperture = Slider("Радиус апертуры, м",source.Aperture,0,1,ref y);
            source.MinLifetime = Slider("Жизнь от, с",source.MinLifetime,.1f,20,ref y);
            source.MaxLifetime = Slider("Жизнь до, с",source.MaxLifetime,source.MinLifetime,30,ref y);
            source.Weight = Slider("Вес частицы",source.Weight,.01f,5,ref y);
            source.Charge = Slider("Заряд, усл. ед.",source.Charge,-3,3,ref y);
            source.Mass = Slider("Масса, усл. ед.",source.Mass,.1f,10,ref y);
            float yaw = Mathf.Atan2(source.Direction.Z,source.Direction.X)*Mathf.Rad2Deg;
            float pitch = Mathf.Asin(source.Direction.Y)*Mathf.Rad2Deg;
            yaw = Slider("Азимут, °",yaw,-180,180,ref y);
            pitch = Slider("Наклон, °",pitch,-80,80,ref y);
            source.Direction = new NVector3(Mathf.Cos(yaw*Mathf.Deg2Rad)*Mathf.Cos(pitch*Mathf.Deg2Rad),Mathf.Sin(pitch*Mathf.Deg2Rad),Mathf.Sin(yaw*Mathf.Deg2Rad)*Mathf.Cos(pitch*Mathf.Deg2Rad));
            source.Position.X = Slider("Позиция X",source.Position.X,-12,12,ref y);
            source.Position.Y = Slider("Высота Y",source.Position.Y,.1f,8,ref y);
            source.Position.Z = Slider("Позиция Z",source.Position.Z,-8,8,ref y);
            if (GUI.changed) Session.ChangeEmitter(source);
        }

        void Probes()
        {
            float y = 0; Section("СЕТКА ДОЗИМЕТРОВ",ref y);
            columns = Mathf.RoundToInt(Slider("Столбцы",columns,1,12,ref y,"0"));
            rows = Mathf.RoundToInt(Slider("Ряды",rows,1,12,ref y,"0"));
            probeSize = Slider("Диаметр, м",probeSize,.2f,1.8f,ref y);
            spacing = Slider("Расстояние, м",spacing,.5f,3,ref y);
            if (Button(new Rect(0,y,208,38),"Создать сетку · " + columns*rows,button)) Session.RebuildProbes(columns,rows,probeSize,spacing);
            y += 54; Section("ШКАЛА ДОЗЫ",ref y);
            Session.DoseScale = Slider("Красный при",Session.DoseScale,5,2000,ref y,"0");
            if (Button(new Rect(0,y,208,36),"Сбросить накопленную дозу",button)) Session.ClearDose();
            y += 48; GUI.Label(new Rect(0,y,208,64),"Доза показана в относительных единицах. Датчики измеряют поток, не перекрывая его.",small);
        }

        void Inspector(float x, float y, float available)
        {
            GUI.Label(new Rect(x,y,228,27),"ОБЪЕКТЫ / " + Session.Bodies.Count,heading); y += 38;
            var body = Session.ReadBody(Session.SelectedId);
            float contentHeight = body == null ? 90 + Session.Bodies.Count * 32 : 1010;
            rightScroll = GUI.BeginScrollView(new Rect(x,y,228,available-42),rightScroll,new Rect(0,0,208,contentHeight));
            float row = 0;
            if (body == null)
            {
                GUI.Label(new Rect(0,row,208,52),Session.SelectedId == 0 ? "Выбран излучатель.\nПараметры — слева." : "Выберите объект в сцене\nили в списке ниже.",small); row += 64;
                if (Button(new Rect(0,row,208,28),"Излучатель",button)) { Session.Select(0); tab = 1; }
                row += 36;
                foreach (var item in Session.Bodies)
                {
                    if (Button(new Rect(0,row,208,27),item.Name,button)) { Session.Select(item.Id); rightScroll = Vector2.zero; }
                    row += 32;
                }
            }
            else
            {
                GUI.Label(new Rect(0,row,208,46),body.Name,heading); row += 49;
                GUI.Label(new Rect(0,row,208,24),"Накоплено: " + body.Dose.ToString("0.00"),label); row += 32;
                if (body.Kind == BodyKind.Graphite)
                {
                    GUI.Label(new Rect(0,row,208,40),body.Activated ? "Эмиссия активна\nЗапас: " + body.Reserve.ToString("0.0") : "Ожидает пороговой дозы",small); row += 48;
                }
                GUI.changed = false;
                body.Enabled = Toggle(new Rect(0,row,208,27),body.Enabled," Взаимодействие включено"); row += 38;
                body.Position.X = Slider("Позиция X",body.Position.X,-12,12,ref row);
                body.Position.Y = Slider("Высота Y",body.Position.Y,.1f,8,ref row);
                body.Position.Z = Slider("Позиция Z",body.Position.Z,-8,8,ref row);
                if (body.Kind == BodyKind.Graphite)
                {
                    GUI.Label(new Rect(0,row,208,42),"Размер фиксирован\nØ 0,8 м · высота 3 м",small); row += 50;
                }
                else
                {
                    body.Size.X = Slider(body.IsSphere ? "Диаметр, м" : "Толщина X, м",body.Size.X,.08f,8,ref row);
                    if (!body.IsSphere)
                    {
                        body.Size.Y = Slider("Высота, м",body.Size.Y,.1f,8,ref row);
                        body.Size.Z = Slider("Ширина Z, м",body.Size.Z,.1f,8,ref row);
                        body.Yaw = Slider("Поворот, °",body.Yaw*Mathf.Rad2Deg,-180,180,ref row) * Mathf.Deg2Rad;
                    }
                }
                if (body.Kind == BodyKind.Absorber || body.Kind == BodyKind.Graphite || body.Kind == BodyKind.Moderator)
                    body.Density = Slider("Плотность",body.Density,.01f,8,ref row);
                if (body.Kind == BodyKind.Absorber || body.Kind == BodyKind.Graphite)
                    body.Attenuation = Slider("Коэф. поглощения",body.Attenuation,0,5,ref row);
                if (body.Kind == BodyKind.Magnet) body.FieldStrength = Slider("Поле B, усл. ед.",body.FieldStrength,-15,15,ref row);
                if (body.Kind == BodyKind.Moderator) body.Drag = Slider("Замедление",body.Drag,0,5,ref row);
                if (body.Kind == BodyKind.Mirror) body.Reflectivity = Slider("Отражательная способность",body.Reflectivity,0,1,ref row);
                if (body.Kind == BodyKind.Graphite)
                {
                    body.CriticalDose = Slider("Порог активации",body.CriticalDose,1,1000,ref row,"0");
                    body.SecondaryRate = Slider("Вторичных частиц / с",body.SecondaryRate,0,1500,ref row,"0");
                }
                if (GUI.changed) Session.ChangeBody(body);
                row += 8;
                if (Button(new Rect(0,row,208,34),"Снять выбор",button)) Session.Select(-1); row += 44;
                if (Button(new Rect(0,row,208,34),"Удалить объект",button)) Session.DeleteSelected();
            }
            GUI.EndScrollView();
        }

        void Footer()
        {
            var p = Session.Performance;
            Box(new Rect(16,height-80,width-32,64));
            GUI.Label(new Rect(30,height-69,100,26),p.Fps.ToString("0") + " FPS",heading);
            GUI.Label(new Rect(144,height-69,220,24),"Частицы   " + p.Particles.ToString("N0") + " / 20 000",label);
            GUI.Label(new Rect(144,height-43,220,20),"Время опыта   " + p.Time.ToString("0.0") + " с",small);
            GUI.Label(new Rect(390,height-69,200,24),"CPU процесса   " + p.CpuPercent.ToString("0.0") + "%",label);
            GUI.Label(new Rect(390,height-43,200,20),"Ядро   " + p.SimulationMs.ToString("0.00") + " мс / кадр",small);
            GUI.Label(new Rect(624,height-69,240,24),p.GpuFrameMs > 0 ? "GPU   " + p.GpuFrameMs.ToString("0.00") + " мс" : "GPU   нет данных драйвера",label);
            GUI.Label(new Rect(624,height-43,240,20),p.GpuFrameMs > 0 ? "Бюджет 60 FPS   " + (p.GpuFrameMs/16.667*100).ToString("0") + "%" : "Frame Timing недоступен",small);
            GUI.Label(new Rect(900,height-69,230,24),"Объектов   " + p.Objects, label);
            GUI.Label(new Rect(900,height-43,240,20),"Отставание   " + p.DroppedTime.ToString("0.00") + " с",small);
            GUI.Label(new Rect(width-260,height-69,230,24),Session.Paused ? "●  ПАУЗА" : "●  СИМУЛЯЦИЯ ИДЁТ",heading);
            GUI.Label(new Rect(width-260,height-43,230,20),"Отклонено по лимиту   " + p.CapacityDrops,small);
            GUI.Label(new Rect(292,height-113,width-584,24),"Доза:  бирюзовый → янтарный → красный       Вторичная эмиссия: янтарные частицы",small);
        }

        float Slider(string name, float value, float min, float max, ref float y, string format = "0.00")
        {
            GUI.Label(new Rect(0,y,148,22),name,small);
            GUI.Label(new Rect(146,y,62,22),value.ToString(format),label);
            value = GUI.HorizontalSlider(new Rect(0,y+27,208,18),value,min,max,sliderTrack,sliderThumb); y += 52;
            return value;
        }

        void Section(string text, ref float y) { GUI.Label(new Rect(0,y,208,28),text,heading); y += 36; }
        void Box(Rect rect)
        {
            GUI.DrawTextureWithTexCoords(rect,panelTexture,new Rect(0,0,rect.width/8,rect.height/8));
            Frame(rect,borderTexture);
            GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,12,2),accentTexture);
        }

        void Frame(Rect rect, Texture2D color)
        {
            GUI.DrawTexture(new Rect(rect.x,rect.y,rect.width,2),color);
            GUI.DrawTexture(new Rect(rect.x,rect.yMax-2,rect.width,2),color);
            GUI.DrawTexture(new Rect(rect.x,rect.y,2,rect.height),color);
            GUI.DrawTexture(new Rect(rect.xMax-2,rect.y,2,rect.height),color);
        }

        void ButtonBackground(Rect rect, bool selected)
        {
            GUI.DrawTexture(rect,selected ? activeTexture : buttonTexture);
            Frame(rect,selected ? accentTexture : borderTexture);
        }

        bool Button(Rect rect, string text, GUIStyle style)
        {
            ButtonBackground(rect,style == activeButton);
            if (!GUI.Button(rect, text, style)) return false;
            PlayButtonSound();
            return true;
        }

        bool Toggle(Rect rect, bool value, string text)
        {
            ButtonBackground(rect,value);
            bool next = GUI.Toggle(rect, value, (value ? "[X]" : "[ ]") + text, button);
            if (next != value) PlayButtonSound();
            return next;
        }

        void PlayButtonSound()
        {
            if (buttonClip != null) buttonAudio.PlayOneShot(buttonClip);
        }

        void CreateStyles()
        {
            skin = Instantiate(GUI.skin);
            font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Cascadia Mono", "Arial" },16);
            panelTexture = Pattern(Hex("17252E"),Hex("1D3039"));
            buttonTexture = Texture(Hex("2F404A"));
            activeTexture = Texture(Hex("43636B"));
            borderTexture = Texture(Hex("536F7B"));
            accentTexture = Texture(accent);
            trackTexture = Texture(Hex("273842"));
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15, wordWrap = true, normal = { textColor = ink } };
            small = new GUIStyle(label) { fontSize = 13, normal = { textColor = muted } };
            title = new GUIStyle(label) { fontSize = 28, fontStyle = FontStyle.Bold, normal = { textColor = accent } };
            heading = new GUIStyle(label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = accent } };
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 13, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(8,8,3,3),
                normal = { background = null, textColor = ink }, hover = { background = null, textColor = accent }, active = { background = null, textColor = accent },
                onNormal = { background = null, textColor = accent }, onHover = { background = null, textColor = accent }, onActive = { background = null, textColor = accent } };
            activeButton = new GUIStyle(button) { normal = { background = null, textColor = accent } };
            sliderTrack = new GUIStyle(GUI.skin.horizontalSlider) { fixedHeight = 5, normal = { background = trackTexture } };
            sliderThumb = new GUIStyle(GUI.skin.horizontalSliderThumb) { fixedWidth = 12, fixedHeight = 16,
                normal = { background = accentTexture }, hover = { background = accentTexture }, active = { background = accentTexture } };
            skin.verticalScrollbar.normal.background = trackTexture;
            skin.verticalScrollbarThumb.normal.background = borderTexture;
            skin.verticalScrollbarThumb.hover.background = accentTexture;
            skin.verticalScrollbarThumb.active.background = accentTexture;
            skin.verticalScrollbar.fixedWidth = 11;
            skin.verticalScrollbarThumb.fixedWidth = 9;
        }

        static Texture2D Texture(Color color)
        {
            var texture = new Texture2D(1,1);
            texture.SetPixel(0,0,color);
            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return texture;
        }

        static Texture2D Pattern(Color background, Color dot)
        {
            var texture = new Texture2D(8,8);
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                texture.SetPixel(x,y,x % 4 == 0 && y % 4 == 0 ? dot : background);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.Apply();
            return texture;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex,out var color);
            return color;
        }

        void OnDestroy()
        {
            foreach (var resource in new UnityEngine.Object[] { panelTexture,buttonTexture,activeTexture,borderTexture,accentTexture,trackTexture,font,skin })
                if (resource != null) Destroy(resource);
        }
    }
}
