using UnityEngine;

namespace RecycleKnight.Prototype
{
    public static class QuestNavigation
    {
        private static Texture2D arrow;
        private static readonly int[] arrowsPerDirection = new int[8];
        private static int arrowFrame = -1;
        public static void Draw(string objective,Vector3 target,QuestOneArt art,string prompt=null)
        {
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.depth=-70;
                float scale=Mathf.Clamp(Screen.height/720f,.65f,1.5f);
                // Home quest text is drawn once below the compact resource counters by GameStatusHUD.
                if(!string.IsNullOrEmpty(objective)&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="HCMUTHome")
                {
                    float hudScale=Mathf.Clamp(Mathf.Min(Screen.width/960f,Screen.height/720f),.65f,1.15f);
                    // Sits under the combat card (GameStatusHUD) with the same width and skin.
                    float width=Mathf.Min(300*hudScale,Screen.width-24*hudScale),textWidth=width-28*hudScale;
                    float textHeight=Mathf.Max(20*hudScale,HudSkin.TextHeight(objective,textWidth,14*hudScale));
                    var area=new Rect(12*hudScale,170*hudScale,width,textHeight+22*hudScale);
                    HudSkin.Panel(area,hudScale);
                    HudSkin.Label(new Rect(area.x+14*hudScale,area.y+11*hudScale,textWidth,textHeight),objective,14*hudScale,HudSkin.Text,
                        false,TextAnchor.UpperLeft,true,hudScale);
                }
                var camera = Camera.main;
                if(camera!=null)
                {
                    var point=camera.WorldToScreenPoint(target+Vector3.up*.7f);
                    float x=Mathf.Clamp(point.x,28,Screen.width-28),y=Mathf.Clamp(Screen.height-point.y,200*scale,Screen.height-85*scale);
                    if(string.IsNullOrEmpty(objective))
                    {
                        var icon=new Rect(x-22*scale,y-25*scale+Mathf.Sin(Time.unscaledTime*3)*4,44*scale,44*scale);
                        if(art!=null)art.DrawIcon(icon,7);
                    }
                    else if(Event.current.type==EventType.Repaint && prompt==null)
                    {
                        var player=SceneReferences.Find<PlayerMovement2D>();
                        if(player!=null)DrawArrow(camera, player.transform.position, target, scale);
                    }
                    if(prompt!=null)
                    {
                        // Talk prompts only appear when the player stands next to that person, so anchor the
                        // tag under the player rather than at the quest target (which can be far away).
                        var player=SceneReferences.Find<PlayerMovement2D>();
                        var anchor=player!=null?camera.WorldToScreenPoint(player.transform.position):point;
                        float px=Mathf.Clamp(anchor.x,28,Screen.width-28),py=Mathf.Clamp(Screen.height-anchor.y+34*scale,60*scale,Screen.height-40*scale);
                        HudSkin.Tag(new Vector2(px,py),prompt,15*scale,scale,Screen.width);
                    }
                }
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }

        private static void DrawArrow(Camera camera, Vector3 player, Vector3 target, float scale)
        {
            if ((target-player).sqrMagnitude < .01f) return;
            if (!TryProjectDirection(camera, player, target, out var origin, out var delta)) return;
            int direction = (Mathf.RoundToInt(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg/45f)+8)%8;
            if (arrowFrame != Time.frameCount)
            {
                System.Array.Clear(arrowsPerDirection, 0, arrowsPerDirection.Length);
                arrowFrame = Time.frameCount;
            }
            float angle = direction*45f;
            const float BobPeriod = 1.3f;
            const float BobDistance = 4f;
            float bob = Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / BobPeriod)) * BobDistance;
            float radius = (56f + arrowsPerDirection[direction]++ * 30f + bob) * scale;
            PaintArrow(origin, angle, radius, 32f * scale);
        }

        internal static void DrawDirectionalArrow(Camera camera, Vector3 player, Vector3 target,
            float distance, float sizeMultiplier, ref float angle)
        {
            if (!TryProjectDirection(camera, player, target, out var origin, out var delta)) return;
            if (delta.sqrMagnitude > .001f) angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            float scale = Mathf.Clamp(Screen.height / 720f, .65f, 1.5f);
            var matrix = GUI.matrix;
            var color = GUI.color;
            int depth = GUI.depth;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.color = Color.white;
                GUI.depth = -70;
                PaintArrow(origin, angle, Mathf.Max(0f, distance) * scale, 32f * Mathf.Max(.1f, sizeMultiplier) * scale);
            }
            finally { GUI.matrix = matrix; GUI.color = color; GUI.depth = depth; }
        }

        private static bool TryProjectDirection(Camera camera, Vector3 player, Vector3 target,
            out Vector2 origin, out Vector2 delta)
        {
            var anchor = Vector3.up * .32f;
            var playerPoint = camera.WorldToScreenPoint(player + anchor);
            var targetPoint = camera.WorldToScreenPoint(target + anchor);
            origin = new Vector2(playerPoint.x, Screen.height - playerPoint.y);
            delta = new Vector2(targetPoint.x - playerPoint.x, playerPoint.y - targetPoint.y);
            return playerPoint.z > 0f;
        }

        private static void PaintArrow(Vector2 origin, float angle, float radius, float size)
        {
            float radians = angle * Mathf.Deg2Rad;
            var center = origin + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
            float padding = size * .6f;
            center.x = Mathf.Clamp(center.x, padding, Screen.width-padding);
            center.y = Mathf.Clamp(center.y, padding, Screen.height-padding);
            var matrix = GUI.matrix;
            var color = GUI.color;
            GUIUtility.RotateAroundPivot(angle, center);
            if (arrow == null) arrow = CreateArrow();
            GUI.color = new Color(color.r, color.g, color.b, color.a * .83f);
            GUI.DrawTexture(new Rect(center.x-size/2, center.y-size/2, size, size), arrow);
            GUI.color = color;
            GUI.matrix = matrix;
        }

        private static Texture2D CreateArrow()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {name="Quest direction arrow", filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp,
                 hideFlags=HideFlags.HideAndDontSave};
            // Right-facing kite. Rotating a single texture keeps all eight directions consistent.
            var corners = new[] { new Vector2(.13f,.19f), new Vector2(.91f,.5f),
                                  new Vector2(.13f,.81f), new Vector2(.32f,.5f) };
            var pixels = new Color32[size*size];
            Color outline = new Color32(15, 40, 48, 255);
            Color highlight = new Color32(219, 255, 248, 255);
            Color teal = new Color32(51, 205, 194, 255);
            for (int y=0; y<size; y++)
            for (int x=0; x<size; x++)
            {
                var point = new Vector2((x+.5f)/size, (y+.5f)/size);
                float edge = DistanceToArrowEdge(point, corners);
                var fill = Color.Lerp(teal, highlight, Mathf.Clamp01((point.y-.24f)/.52f));
                var color = Color.Lerp(outline, fill, Mathf.Clamp01((edge-.045f)*size));
                color.a = Mathf.Clamp01(edge*size+.5f);
                pixels[y*size+x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        private static float DistanceToArrowEdge(Vector2 point, Vector2[] corners)
        {
            bool inside = false;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 a = corners[i];
                Vector2 b = corners[(i+1)%corners.Length];
                Vector2 edge = b-a;
                float along = Mathf.Clamp01(Vector2.Dot(point-a, edge)/edge.sqrMagnitude);
                distance = Mathf.Min(distance, (point-a-edge*along).sqrMagnitude);
                if ((a.y>point.y)!=(b.y>point.y) && point.x<a.x+edge.x*(point.y-a.y)/edge.y)
                    inside = !inside;
            }
            return Mathf.Sqrt(distance) * (inside ? 1f : -1f);
        }
    }
}
