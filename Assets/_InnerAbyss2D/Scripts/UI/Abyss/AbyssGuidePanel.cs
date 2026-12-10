using System;
using System.Collections.Generic;
using System.Text;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// «GUÍA DEL VIAJE» (Pausa · GUÍA): what to do now and how every mechanic works, one topic per page — the current
    /// objective and the followed map mark, the controls (keyboard and gamepad, from the Input Actions), movement,
    /// combat and defence, Cero and Kael, the powers, synchrony and the barriers, sanctuaries and checkpoints, Mutagen
    /// and finds, the map and the guide arrows. Abilities not yet awakened are named as such, never explained ahead.
    /// </summary>
    public sealed class AbyssGuidePanel : MonoBehaviour
    {
        public static readonly string[] Topics =
        {
            "QUÉ HACER AHORA", "CONTROLES", "MOVIMIENTO", "COMBATE Y DEFENSA", "CERO Y KAEL",
            "PODERES", "SINCRONÍA Y BARRERAS", "SANTUARIOS Y PULSOS", "MUTÁGENO Y HALLAZGOS", "MAPA Y FLECHAS"
        };

        private const string Gold = "#FFD98C", Cyan = "#9BFFF0", Dim = "#B0A48C", Green = "#8CF0B4", Red = "#FF8C9B";

        private Action onBack;
        private TextMeshProUGUI heading, body;
        private readonly List<Button> topicButtons = new List<Button>();
        public GameObject FirstSelectable { get; private set; }
        public int Shown { get; private set; } = -1;
        public string BodyText => body != null ? body.text : string.Empty;
        public TextMeshProUGUI BodyLabel => body;

        public static AbyssGuidePanel Create(Transform parent, Action back)
        {
            var frame = AbyssTheme.Rect("Guide", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1640, 960));
            AbyssTheme.Panel("Panel", frame, "panel_organic");
            AbyssTheme.TextAt("Title", frame, "GUÍA DEL VIAJE", 46, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -64), new Vector2(900, 58), TextAlignmentOptions.Center);
            AbyssTheme.Divider(frame, new Vector2(.5f, 1f), new Vector2(0, -102), 520);
            var panel = frame.gameObject.AddComponent<AbyssGuidePanel>();
            panel.onBack = back;
            panel.Build(frame);
            return panel;
        }

        private void Build(RectTransform frame)
        {
            var list = AbyssTheme.Rect("Topics", frame, new Vector2(0f, .5f), new Vector2(.5f, .5f), new Vector2(270, -40), new Vector2(400, 780));
            for (int i = 0; i < Topics.Length; i++)
            {
                int index = i;
                var b = AbyssTheme.Button("Topic " + i, list, Topics[i], new Vector2(390, 56), () => Show(index));
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 330 - i * 64);
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.fontSize = 21f;
                label.enableAutoSizing = true; label.fontSizeMin = 15f; label.fontSizeMax = 21f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                b.gameObject.AddComponent<MenuSelectionReporter>().Selected = _ => Show(index);
                topicButtons.Add(b);
            }
            var back = AbyssTheme.Button("Back", list, "VOLVER", new Vector2(390, 56), () => onBack?.Invoke());
            back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 330 - Topics.Length * 64 - 14);
            FirstSelectable = topicButtons[0].gameObject;

            var page = AbyssTheme.Rect("Page", frame, new Vector2(1f, .5f), new Vector2(.5f, .5f), new Vector2(-640, -40), new Vector2(1150, 780));
            AbyssTheme.Image("Page veil", page, "panel_soft", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1150, 780), new Color(.1f, .03f, .05f, .55f)).preserveAspect = false;
            heading = AbyssTheme.TextAt("Heading", page, string.Empty, 32, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -44), new Vector2(1060, 44), TextAlignmentOptions.Left, new Color32(255, 217, 140, 255));
            heading.textWrappingMode = TextWrappingModes.NoWrap;
            body = AbyssTheme.TextAt("Body", page, string.Empty, 22, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -26), new Vector2(1060, 650), TextAlignmentOptions.TopLeft, AbyssTheme.Ivory);
            body.enableAutoSizing = true; body.fontSizeMin = 15f; body.fontSizeMax = 22f;
            body.lineSpacing = 6f;
            body.richText = true;
            Show(0);
        }

        public void Show(int topic)
        {
            topic = Mathf.Clamp(topic, 0, Topics.Length - 1);
            Shown = topic;
            heading.text = Topics[topic];
            body.text = Page(topic);
        }

        // ------------------------------------------------------------------ pages

        /// <summary>The text of a topic for the current game (tests read every page).</summary>
        public static string Page(int topic) => topic switch
        {
            0 => WhatNow(),
            1 => Controls(),
            2 => Movement(),
            3 => Combat(),
            4 => Pair(),
            5 => Powers(),
            6 => SynchronyAndBarriers(),
            7 => Rests(),
            8 => Finds(),
            _ => MapAndArrows()
        };

        private static string C(string color, string text) => $"<color={color}>{text}</color>";
        private static string Key(string keyboard, string pad) => $"<b>{keyboard}</b> {C(Dim, "/")} <b>{pad}</b>";

        private static string WhatNow()
        {
            var director = GameplayDirector2D.Instance;
            var sb = new StringBuilder();
            string objective = director != null ? director.CurrentObjective : null;
            sb.AppendLine(C(Gold, "OBJETIVO PRINCIPAL"));
            sb.AppendLine(string.IsNullOrEmpty(objective) ? "No hay un objetivo de la historia ahora mismo: explora libremente." : objective);
            if (director != null && director.Active != null && !string.IsNullOrEmpty(objective))
            {
                // progressive help, level 3 (QA 2026-12-09): where, which way, the ability, what keeps the way closed and
                // the chambers of the route (unvisited ones unnamed)
                var o = StoryObjectives2D.Current(director.Layout);
                if (o != null)
                    sb.AppendLine(C(Dim, StoryObjectives2D.Explain(director.Layout, director.Active.transform.position, o, true,
                        director.Map != null ? director.Map.IsRoomVisited : (System.Func<LayoutRoom2D, bool>)null)));
            }
            sb.AppendLine();
            var mark = director != null && director.Map != null ? director.Map.FollowedMarker : null;
            sb.AppendLine(C(Cyan, "TU MARCA"));
            if (mark != null && director.Active != null)
                sb.AppendLine("Sigues una marca del mapa; está " + AbyssHud.Heading(new Vector2(mark.x, mark.y) - (Vector2)director.Active.transform.position) + ". La flecha cian te lleva hasta ella.");
            else
                sb.AppendLine("No sigues ninguna. En el mapa, pon una marca donde quieras ir (un santuario, un secreto, un lugar al que volver) y la flecha cian te guiará.");
            sb.AppendLine();
            sb.AppendLine(C(Gold, "SI NO SABES POR DÓNDE SEGUIR"));
            sb.AppendLine("• Quédate quieto un momento: la <color=#FFD98C>flecha dorada</color> aparece junto a tu personaje y señala el paso siguiente por las cámaras, no en línea recta.");
            sb.AppendLine("• Abre el mapa con " + Key("M", "Select") + ": el objetivo late en dorado.");
            sb.AppendLine("• Una barrera cerrada te dice qué necesita al tocarla. Muchas piden un poder concreto o actuar juntos.");
            sb.AppendLine("• Habla con quien encuentres: " + Key("E", "B") + ".");
            sb.Append(C(Dim, "En Opciones · Guía puedes mostrar las flechas siempre o desactivarlas."));
            return sb.ToString();
        }

        private static string Controls()
        {
            string Row(string action, string keyboard, string pad) => $"{action}<pos=46%><b>{keyboard}</b><pos=74%><b>{pad}</b>";
            var sb = new StringBuilder();
            sb.AppendLine($"{C(Dim, "ACCIÓN")}<pos=46%>{C(Dim, "TECLADO Y RATÓN")}<pos=74%>{C(Dim, "MANDO")}");
            sb.AppendLine(Row("Moverse", "A / D  (W / S)", "Stick izquierdo"));
            sb.AppendLine(Row("Saltar", "Espacio", "A"));
            sb.AppendLine(Row("Impulso", "Shift izquierdo", "RT"));
            sb.AppendLine(Row("Golpe", "J  ·  clic izquierdo", "X"));
            sb.AppendLine(Row("Golpe dirigido", "W / S + golpe", "Stick ↑ / ↓ + X"));
            sb.AppendLine(Row("Defensa (guardia / esquiva)", "K  ·  clic derecho", "LT"));
            sb.AppendLine(Row("Usar el poder elegido", "Q", "Y"));
            sb.AppendLine(Row("Elegir poder", "1  ·  2  ·  3", "Cruceta ←  ↑  →"));
            sb.AppendLine(Row("Cambiar de protagonista", "Tab", "RB"));
            sb.AppendLine(Row("Interactuar · hablar · órdenes", "E", "B"));
            sb.AppendLine(Row("Sincronía", "F", "LB"));
            sb.AppendLine(Row("Mapa", "M", "Select"));
            sb.AppendLine(Row("Pausa · volver", "Esc", "Start  ·  B"));
            sb.Append(C(Dim, "Vínculo infeccioso de Cero: mantén E (B) un segundo en suelo firme."));
            return sb.ToString();
        }

        private static string Movement()
        {
            bool doubleJump = GameSession.HasFlag("ability.double_jump"), tripleJump = GameSession.HasFlag("ability.triple_jump");
            var sb = new StringBuilder();
            sb.AppendLine("• Corre con " + Key("A / D", "stick") + " y salta con " + Key("Espacio", "A") + ". Cuanto más mantienes el salto, más alto llegas.");
            sb.AppendLine("• El " + C(Gold, "impulso") + " (" + Key("Shift", "RT") + ") es un avance corto y rápido: sirve para cruzar huecos y ganar distancia.");
            sb.AppendLine("• " + C(Gold, "Doble salto") + ": " + (doubleJump ? "salta otra vez en el aire." : C(Dim, "aún no despertado.")));
            sb.AppendLine("• " + C(Gold, "Triple salto") + ": " + (tripleJump ? "un tercer impulso en el aire, para los sellos y salientes más altos." : C(Dim, "aún no despertado.")));
            sb.AppendLine("• Las " + C(Cyan, "corrientes") + " de aire te elevan mientras estás dentro: déjate llevar y sal por arriba.");
            sb.AppendLine("• Algunas plataformas se " + C(Red, "desmoronan") + " al pisarlas y otras se mueven: no te detengas sobre ellas.");
            sb.AppendLine("• Si caes a un pozo sin fondo, vuelves a terreno firme con algo de daño.");
            sb.Append(C(Dim, "Las " + C(Cyan, "venas") + " marcadas te llevan de un barrio a otro: acércate y pulsa E (B)."));
            return sb.ToString();
        }

        private static string Combat()
        {
            var sb = new StringBuilder();
            sb.AppendLine("• " + C(Gold, "Golpe") + " con " + Key("J / clic", "X") + ". Con arriba o abajo a la vez, el golpe va en esa dirección (útil contra lo que vuela y desde el aire).");
            sb.AppendLine("• " + C(Gold, "Defensa") + " con " + Key("K / clic derecho", "LT") + ", distinta para cada uno:");
            sb.AppendLine("   " + C(Red, "Kael") + ": mantén para cubrirte de frente. Si pulsas justo antes del golpe, haces un " + C(Gold, "parry") + " que aturde al atacante.");
            sb.AppendLine("   " + C(Green, "Cero") + ": púlsalo para esquivar con un salto corto en el que no recibe daño. En el último instante es una " + C(Gold, "esquiva precisa") + ".");
            sb.AppendLine("• Tu " + C(Red, "vida") + " son los orbes rojos y tu " + C(Cyan, "energía") + " los cian. Los golpes que aciertas recargan energía; los poderes la gastan.");
            sb.AppendLine("• Lee a los enemigos: antes de atacar se tensan, brillan o suenan. Ese aviso es tu momento para defenderte o apartarte.");
            sb.AppendLine("• Los " + C(Gold, "jefes") + " abren ventanas: cuando quedan aturdidos o muestran su núcleo, castígalos.");
            sb.Append(C(Dim, "Los nódulos rojos y cian del entorno devuelven un orbe de vida o de energía al tocarlos, y vuelven a crecer."));
            return sb.ToString();
        }

        private static string Pair()
        {
            var sb = new StringBuilder();
            sb.AppendLine("• Juegas con uno; el otro te acompaña. Cambia con " + Key("Tab", "RB") + " cuando quieras: cada uno tiene sus golpes, su defensa y sus poderes.");
            sb.AppendLine("• Cada uno tiene su propia " + C(Red, "vida") + " y su propia " + C(Cyan, "energía") + ": cambiar de personaje también es repartir el desgaste.");
            sb.AppendLine("• El compañero te sigue, se reagrupa si te alejas y lucha contigo: " + C(Red, "Kael") + " protege y bloquea, " + C(Green, "Cero") + " esquiva y golpea rápido. En los jefes solo aprovecha sus aperturas.");
            sb.AppendLine("• Si el compañero cae, se queda " + C(Gold, "de rodillas") + ": no lucha ni recibe más daño, y no puedes cambiar a él. Se levanta con 1 de vida cuando no quedan enemigos cerca.");
            sb.AppendLine("• " + C(Gold, "Órdenes") + ": junto a tu compañero pulsa " + Key("E", "B") + " para que espere quieto («espera aquí») o vuelva a seguirte («sígueme»). Sirve para las placas que necesitan a alguien encima.");
            sb.Append(C(Dim, "Si el que controlas cae, los dos volvéis al último pulso de control."));
            return sb.ToString();
        }

        private static string Powers()
        {
            string Line(string id, string owner, string cost, string what)
            {
                bool awake = GameSession.IsPowerUnlocked(id);
                string name = C(owner == "Kael" ? Red : Green, PowerIds.DisplayName(id));
                return awake ? $"• {name} {C(Dim, "(" + owner + " · " + cost + ")")}: {what}" : $"• {name}: {C(Dim, "aún no despertado.")}";
            }
            var sb = new StringBuilder();
            sb.AppendLine("Elige el poder con " + Key("1 · 2 · 3", "cruceta") + " y úsalo con " + Key("Q", "Y") + ". Gastan la energía de quien lo usa.");
            sb.AppendLine();
            sb.AppendLine(Line(PowerIds.CeroPulse, "Cero", "1 de energía", "una onda alrededor de Cero que daña y aparta a los enemigos cercanos."));
            sb.AppendLine(Line(PowerIds.CeroInfiltration, "Cero", "sin coste", "con ella elegida, acércate a un velo denso marcado y Cero se cuela por él."));
            sb.AppendLine(Line(PowerIds.CeroRupture, "Cero", "2 de energía", "una carga breve y un estallido que rompe el tejido frágil y empuja a los enemigos."));
            sb.AppendLine(Line(PowerIds.KaelBarrier, "Kael", "1 de energía", "una burbuja que envuelve a Kael unos segundos y anula el daño enemigo que recibe."));
            sb.AppendLine(Line(PowerIds.KaelPurifyingCut, "Kael", "2 de energía", "un tajo cian al frente que limpia las costras infectadas y daña lo que cruza."));
            sb.AppendLine(Line(PowerIds.KaelContainmentImpact, "Kael", "2 de energía", "desde el aire, Kael cae en picado: rompe suelos fracturados, despierta anclajes y aparta a los enemigos."));
            sb.AppendLine();
            sb.Append(C(Dim, "Si un poder no responde, el HUD dice por qué: sin energía, en recarga o aún dormido."));
            return sb.ToString();
        }

        private static string SynchronyAndBarriers()
        {
            bool sync = GameSession.HasFlag(Synchrony2D.UnlockFlag);
            var sb = new StringBuilder();
            sb.AppendLine(C(Gold, "SINCRONÍA") + " (" + Key("F", "LB") + "): " + (sync
                ? "con los dos juntos y libres, actuáis a la vez. Abre los mecanismos dobles (esfínteres gemelos) y, en combate, daña y aturde a los enemigos de alrededor. Después necesita recargarse."
                : C(Dim, "aún no despertada.")));
            sb.AppendLine();
            sb.AppendLine(C(Gold, "BARRERAS") + " " + C(Dim, "(al tocar una cerrada, te dice qué necesita)"));
            sb.AppendLine("• " + C(Cyan, "Velo de zarcillos") + ": cualquier corte de espada lo abre.");
            sb.AppendLine("• " + C(Cyan, "Velo denso") + ": solo lo cruza la Infiltración de Cero.");
            sb.AppendLine("• " + C(Cyan, "Costra infectada") + ": la limpia el Corte purificador de Kael.");
            sb.AppendLine("• " + C(Cyan, "Tejido frágil") + ": lo revienta la Ruptura de Cero.");
            sb.AppendLine("• " + C(Cyan, "Suelo fracturado y anclajes") + ": responden al Impacto de Kael.");
            sb.AppendLine("• " + C(Cyan, "Esfínter gemelo") + ": solo se abre con una Sincronía a su lado.");
            sb.AppendLine("• " + C(Cyan, "Placa cooperativa") + ": uno se queda encima (orden «espera aquí») mientras el otro pasa.");
            sb.Append("• " + C(Cyan, "Válvulas y palancas") + ": acércate y pulsa " + Key("E", "B") + "; suelen abrir atajos.");
            return sb.ToString();
        }

        private static string Rests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("• " + C(Gold, "Santuarios") + ": pulsa " + Key("E", "B") + " para descansar. Recuperan la vida y la energía de los dos, " + C(Gold, "guardan la partida") + " y pasan a ser tu punto de reaparición. Allí se compran las mejoras.");
            sb.AppendLine("• " + C(Gold, "Pulsos de control") + ": se activan solos al pasar («Pulso de control registrado»). Si caes, los dos volvéis al último sin recargar la zona. No guardan en disco.");
            sb.AppendLine("• " + C(Gold, "Vínculo infeccioso") + " (Cero): mantén " + Key("E", "B") + " un segundo en suelo firme, sin enemigos cerca. Cuesta 1 de energía, guarda la partida y crea un punto de reaparición allí. No cura. Solo hay uno activo.");
            sb.AppendLine("• Al " + C(Red, "caer") + ", vuelves al último pulso o santuario. Lo recogido se conserva.");
            sb.Append(C(Dim, "«Continuar» en el menú principal carga la última partida guardada: un santuario o un vínculo."));
            return sb.ToString();
        }

        private static string Finds()
        {
            var sb = new StringBuilder();
            sb.AppendLine("• " + C(Gold, "Mutágeno") + ": cristales repartidos por el mundo y la recompensa de cada jefe. Se gasta en un " + C(Gold, "santuario") + " en las mejoras de cada uno:");
            sb.AppendLine("   " + C(Green, "Cero") + ": Evolución, Movilidad y Supervivencia.   " + C(Red, "Kael") + ": Defensa, Combate y Resistencia.");
            sb.AppendLine("   Desde la pausa (MEJORAS) puedes consultarlas en cualquier momento.");
            sb.AppendLine("• " + C(Red, "Fragmentos vitales") + ": aumentan la vida máxima. " + C(Cyan, "Fragmentos de energía") + ": aumentan la energía máxima.");
            sb.AppendLine("• " + C(Cyan, "Fragmentos de memoria") + ": recuerdos del organismo. En un " + C(Gold, "Núcleo de Memoria") + " se gastan para revelar el contorno de un sector en el mapa.");
            sb.AppendLine("• Los " + C(Gold, "secretos") + " existen: paredes y velos que no estorban al camino principal, salas que el mapa insinúa junto a las que ya conoces. Muchos piden un poder que despertarás más tarde: márcalos en el mapa y vuelve.");
            sb.Append(C(Dim, "La pausa muestra tu mutágeno y tus fragmentos de memoria."));
            return sb.ToString();
        }

        private static string MapAndArrows()
        {
            var sb = new StringBuilder();
            sb.AppendLine("• Abre el mapa con " + Key("M", "Select") + ". Muestra las cámaras exploradas, los santuarios, los pulsos de control, los pasos sellados y el objetivo en " + C(Gold, "dorado") + ".");
            sb.AppendLine("• Zoom con la rueda o " + Key("+ / −", "gatillos") + "; desplázate arrastrando o con " + Key("WASD", "stick") + ".");
            sb.AppendLine("• " + C(Cyan, "Marcas") + ": un clic (o " + C(Cyan, "A") + " con la retícula del mando) pone una marca y la flecha " + C(Cyan, "cian") + " te guía hasta ella, también fuera de la historia: un santuario, un secreto, un lugar al que volver. Cerca de un santuario, la marca se coloca encima.");
            sb.AppendLine("   Sobre una marca: un clic (A) la sigue o deja de seguirla. Clic derecho (X) la quita; Supr (Y) las borra todas. Al llegar, la flecha cian se apaga y la marca queda.");
            sb.AppendLine("• La flecha " + C(Gold, "dorada") + " lleva al objetivo de la historia. Aparece al cambiar de objetivo, al cerrar el mapa, al reaparecer, cuando te quedas quieto y, de vez en cuando, si el destino está lejos. Cerca del destino se apaga y una columna de luz lo señala.");
            sb.Append(C(Dim, "Opciones · Guía: «Flecha al objetivo» (automática, siempre, desactivada) y «Señales del mapa»."));
            return sb.ToString();
        }
    }
}
