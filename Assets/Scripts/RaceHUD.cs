using UnityEngine;

namespace StarSproutRally
{
    public sealed class RaceHUD : MonoBehaviour
    {
        GUIStyle title, subtitle, text, small, button, panel, itemCard, speedText;
        Texture2D panelTexture, itemTexture, buttonTexture, buttonHoverTexture, meterTexture, driftTexture, boostTexture;

        void Init()
        {
            panelTexture = Solid(new Color(.035f, .045f, .1f, .9f));
            itemTexture = Solid(new Color(.08f, .3f, .34f, .92f));
            buttonTexture = Solid(new Color(.08f, .7f, .54f, 1f));
            buttonHoverTexture = Solid(new Color(.2f, .9f, .68f, 1f));
            meterTexture = Solid(new Color(.14f, .17f, .24f, 1f));
            driftTexture = Solid(new Color(.25f, .95f, .8f));
            boostTexture = Solid(new Color(1f, .48f, .12f));
            title = new GUIStyle(GUI.skin.label) { fontSize = 48, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.94f, 1f, .82f) } };
            subtitle = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.36f, .95f, .8f) } };
            text = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            small = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(.72f, .8f, .86f) } };
            speedText = new GUIStyle(text) { fontSize = 19, alignment = TextAnchor.MiddleRight };
            button = new GUIStyle(GUI.skin.button) { fontSize = 24, fontStyle = FontStyle.Bold, normal = { background = buttonTexture, textColor = new Color(.02f, .08f, .09f) }, hover = { background = buttonHoverTexture, textColor = new Color(.02f, .08f, .09f) }, active = { background = buttonHoverTexture, textColor = Color.white } };
            button.border = new RectOffset(8, 8, 8, 8);
            panel = new GUIStyle(GUI.skin.box) { normal = { background = panelTexture } };
            panel.border = new RectOffset(10, 10, 10, 10);
            itemCard = new GUIStyle(panel) { normal = { background = itemTexture } };
        }

        void OnGUI()
        {
            if (title == null) Init(); var race = RaceManager.Instance; var p = race.Player; if (!p) return;
            if (race.State == RaceState.Menu)
            {
                float width = Mathf.Min(640f, Screen.width - 40f);
                Rect card = new(Screen.width * .5f - width * .5f, Screen.height * .5f - 205f, width, 410f);
                GUI.Box(card, GUIContent.none, panel);
                ShadowLabel(new Rect(0, card.y + 26f, Screen.width, 62f), "STARSPROUT RALLY", title);
                GUI.Label(new Rect(0, card.y + 84f, Screen.width, 34f), "星芽杯・月瓣森林站", subtitle);
                GUI.Label(new Rect(card.x + 62f, card.y + 132f, card.width - 124f, 132f), "WASD / 方向鍵　駕駛\nShift　　　　　蓄力漂移\nSpace　　　　　煞車\nE / R　　　　 道具 / 回到賽道", text);
                if (GUI.Button(new Rect(Screen.width * .5f - 130f, card.y + 270f, 260f, 62f), "開始比賽", button)) race.Begin();
                GUI.Label(new Rect(card.x + 30f, card.y + 350f, card.width - 60f, 34f), "原創角色・原創世界觀・3 圈星光競速", small);
                return;
            }

            Rect raceCard = new(22f, 20f, 285f, 126f);
            GUI.Box(raceCard, GUIContent.none, panel);
            GUI.Label(new Rect(42f, 32f, 250f, 104f), $"第 {Mathf.Min(p.Lap + 1, RaceManager.TotalLaps)} / {RaceManager.TotalLaps} 圈\n排名 {p.Place} / {race.Racers.Count}\n時間 {race.RaceTime:0.00}", text);

            Rect heldCard = new(Screen.width - 302f, 20f, 280f, 84f);
            GUI.Box(heldCard, GUIContent.none, itemCard);
            GUI.Label(new Rect(heldCard.x + 18f, heldCard.y + 10f, 245f, 30f), "目前道具", small);
            GUI.Label(new Rect(heldCard.x + 18f, heldCard.y + 36f, 245f, 36f), ItemName(p.HeldItem), subtitle);

            Rect speedCard = new(Screen.width - 302f, Screen.height - 92f, 280f, 66f);
            GUI.Box(speedCard, GUIContent.none, panel);
            GUI.Label(new Rect(speedCard.x + 16f, speedCard.y + 10f, 245f, 28f), $"速度 {Mathf.Abs(p.Speed):0}　{(p.IsBoosting ? "加速中" : p.IsDrifting ? "漂移蓄力" : "巡航")}", speedText);
            DrawMeter(new Rect(speedCard.x + 18f, speedCard.y + 43f, 244f, 9f), p.IsBoosting ? 1f : p.DriftCharge01, p.IsBoosting ? new Color(1f, .48f, .12f) : new Color(.25f, .95f, .8f));

            if (race.State == RaceState.Countdown) ShadowLabel(new Rect(0, Screen.height / 2 - 65, Screen.width, 100), race.Countdown > .7f ? Mathf.CeilToInt(race.Countdown - .7f).ToString() : "GO!", title);
            if (race.State == RaceState.Finished)
            {
                Rect finish = new(Screen.width / 2f - 270f, Screen.height / 2f - 155f, 540f, 310f);
                GUI.Box(finish, GUIContent.none, panel);
                ShadowLabel(new Rect(0, finish.y + 34f, Screen.width, 70f), $"完賽！第 {p.Place} 名", title);
                GUI.Label(new Rect(finish.x + 100f, finish.y + 118f, 340f, 45f), $"月瓣盃成績　{race.RaceTime:0.00} 秒", subtitle);
                if (GUI.Button(new Rect(Screen.width / 2f - 130f, finish.y + 202f, 260f, 62f), "再跑一次", button)) race.Restart();
            }
        }

        void ShadowLabel(Rect rect, string value, GUIStyle style)
        {
            Color original = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, .68f);
            Rect shadow = rect; shadow.x += 3f; shadow.y += 3f;
            GUI.Label(shadow, value, style);
            style.normal.textColor = original;
            GUI.Label(rect, value, style);
        }

        void DrawMeter(Rect rect, float amount, Color color)
        {
            GUI.DrawTexture(rect, meterTexture);
            if (amount > 0f) GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(amount), rect.height), color.r > .9f ? boostTexture : driftTexture);
        }

        static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        static string ItemName(ItemType i) => i switch { ItemType.Boost => "星芽渦輪", ItemType.Pulse => "脈衝球", ItemType.Mine => "螢光地雷", ItemType.Shield => "泡泡護盾", _ => "無" };
    }
}
