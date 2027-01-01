// <copyright file="LocalePT_PT.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Localization/LocalePT_PT.cs
// Purpose: European Portuguese locale Options UI settings.

using System.Collections.Generic;
using Colossal;

namespace RoadRailSpeeds
{

    public sealed class LocalePT_PT : IDictionarySource
    {
        private readonly SpeedLimitsSetting m_Setting;

        public LocalePT_PT(SpeedLimitsSetting setting)
        {
            m_Setting = setting;
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors,
            Dictionary<string, int> indexCounts)
        {
            // Options menu title keeps English first for stable sorting.
            string title = $"{Mod.ModName} (Todos os limites de velocidade)";

            return new Dictionary<string, string>
            {
                // Mod title and tabs
                { m_Setting.GetSettingsLocaleID(), title },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kMainTab), "Ações" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kBicycleTab), "Bicicletas" },
                { m_Setting.GetOptionTabLocaleID(SpeedLimitsSetting.kAboutTab), "Sobre" },

                // Groups
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kDisplayGroup), "Opções de apresentação" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kKeybindsGroup), "Atalhos de teclado" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kPersonalStatusGroup),     "Status dos veículos pessoais" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kResetGroup), "Repor predefinições do jogo" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kUsageGroup), "Utilização" },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutInfoGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutLinksGroup), string.Empty },
                { m_Setting.GetOptionGroupLocaleID(SpeedLimitsSetting.kAboutDebugGroup), "Debug / Registo" },

                // Optional invisible-network hotkey (unassigned by default).
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "Atalho de redes invisíveis" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ToggleInvisibleMarkersBinding)), "Clique em «não definido» e escolha uma tecla. Funciona mesmo com o ASL fechado." },

                // Speed unit preference
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "Localização do botão do painel" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelButtonLocation)), "Escolha o canto superior direito ou esquerdo, ou apenas o menu universal de mods (UMM)." },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopRight), "Canto superior direito + UMM (predefinição)" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.TopLeft), "Canto superior esquerdo + UMM" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.ButtonLocation.UniversalMenu), "Apenas menu universal de mods (UMM)" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)), "Unidades de velocidade" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SpeedUnitPreference)),
                    "Escolhe as unidades do painel e dos sinais flutuantes.\n" +
                    "<AUTO> segue o tipo de mapa:\n" +
                    "- EU = KM/H, NA = MPH.\n" +
                    "Selecionar <KM/H ou MPH> força essa apresentação."
                },

                // Panel behavior
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)), "Sincronizar cursor com o segmento" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.SyncSliderWithSelection)),
                    "**[ ✓ ] Recomendado: ativado**\n" +
                    "Ativado: clicar num segmento move o cursor para a velocidade atual dele, em vez de começar em 5.\n" +
                    "- Se escolheres vários segmentos, o primeiro continua a definir a posição inicial do cursor.\n" +
                    "Desativado: clicar noutro segmento mantém o último alvo."
                },

                // Slider increment
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)), "Passo do cursor no painel" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.PanelSliderIncrement)),
                    "Define o passo do cursor no painel de limites de velocidade da cidade.\n" +
                    "<Predefinição = 10>"
                },

                // Tooltip font scale
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)), "Tamanho do texto de ajuda" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.TooltipFontScale)),
                    "Este mod permite texto maior nas caixas de ajuda ao passar o cursor sobre funções de limite de velocidade.\n" +
                    "<Predefinição 115%>"
                },

                // Double speed display
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)), "Mostrar velocidades duplicadas do jogo" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DoubleSpeedDisplay)),
                    "<Desligado> mostra uma escala mais simples, normalmente mais próxima das marcações da estrada.\n" +
                    "<Ligado> faz o painel e o texto flutuante mostrarem a escala interna mais alta do jogo.\n" +
                    "Útil se outro mod de dicas ou o Scene Explorer mostrar os valores internos duplicados do jogo e quiseres que coincidam.\n" +
                    "**Isto só altera a apresentação;** as velocidades guardadas <não mudam realmente>.\n" +
                    "Se for confuso, deixa Desligado. Os carros movem-se da mesma forma com Ligado ou Desligado.\n" +
                    "Nota: <as marcações da estrada são elementos gráficos> e podem não corresponder aos dados reais de velocidade do modelo do jogo. Um sinal de 35 mph pode representar ~31 mph. O jogo define primeiro as velocidades das estradas no sistema métrico e depois converte-as."
                },

                // Enum values
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Auto), "AUTO" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Metric), "KM/H" },
                { m_Setting.GetEnumValueLocaleID(SpeedLimitsSetting.SpeedUnit.Imperial), "MPH" },

                // Personal vehicle status
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)), "Grupo das bikes" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary1)),
                    "Bicicletas e scooters elétricos.\n" +
                    "**Ativo** = tem uma faixa atual (em movimento).\n" +
                    "**Total estacionado** = inclui todos os flags Parked de qualquer lugar, não só estacionamentos."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)), "Grupo dos carros" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary2)),
                    "Somente carros pessoais (exclui o grupo das bikes).\n" +
                    "**Ativo** = tem uma faixa atual (em movimento).\n" +
                    "**Estacionado** = todos os **ParkedCar**, não só estacionamentos.\n" +
                    "A varredura só roda enquanto o menu Opções está aberto, não durante o gameplay da cidade, então sem preocupação com FPS."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)), "Carros estacionados ocultos" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.StatusSummary3)),
                    "**Total na borda OC** = veículos do grupo de carros com ParkedCar na conexão Outside City (OC).\n" +
                    "Algumas cidades mostram muitos carros presos estacionados na conexão Outside City.\n" +
                    "Use <Log hidden cars> para um exemplo de detalhamento dos carros ocultos."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)), "Registrar carros ocultos" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.LogBorderHiddenCars)),
                    "Escreve um relatório único em **Logs/AllSpeedLimits.log**.\n" +
                    "Inclui total + detalhamento Bucket A/B/C e números de ID de exemplo.\n" +
                    "Use o mod Scene Explorer para ir aos IDs de entidade Vehicle listados e investigar."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)), "Abrir log" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLogFromStatus)),
                    "Abre **Logs/AllSpeedLimits.log** se existir.\n" +
                    "Se o ficheiro ainda não existir, abre a pasta Logs."
                },

                // Status fallback keys
                { "ASL_PERSONAL_STATUS_NOT_LOADED",     "Status não carregado." },
                { "ASL_PERSONAL_STATS_NOT_AVAIL",       "Sem cidade... ¯\\_(ツ)_/¯ ...Sem estatísticas" },
                { "ASL_PERSONAL_STATS_CARS_NOT_AVAIL",  "rode a cidade por alguns minutos para obter dados." },

                // Status rows
                { "ASL_PERSONAL_STATS_BIKES_ROW1", "{0} ativos | {1} bikes | {2} scooters | {3} / {4} estacionados/total" },
                { "ASL_PERSONAL_STATS_CARS_ROW2",  "{0} ativos | {1} estacionados | {2} total | {3} trailers" },

                // Row3 shows TOTAL OC hidden
                { "ASL_PERSONAL_STATS_CARS_ROW3",  "{0} ocultos na borda OC | atualizado {1}" },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)), "Repor velocidades predefinidas do jogo" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "Limpeza opcional antes de remover o mod.\n" +
                    "Usa isto <apenas> se não quiseres manter as velocidades personalizadas deste mod.\n" +
                    "Não é necessário para remover o mod. As velocidades personalizadas podem ficar na cidade sem este mod.\n" +
                    "<============>\n" +
                    "\n" +
                    "Este botão repõe as predefinições conhecidas do jogo onde este mod aplicou velocidades personalizadas.\n" +
                    "Quando terminar, guarda num **NOVO FICHEIRO** antes de remover o mod.\n" +
                    "Se removeres o mod sem usar isto, as velocidades personalizadas ficam até mudares estradas, carris ou vias navegáveis."
                },

                { m_Setting.GetOptionWarningLocaleID(nameof(SpeedLimitsSetting.ClearAllCustomSpeeds)),
                    "Isto repõe todos os limites de velocidade personalizados aplicados por este mod para predefinições conhecidas do jogo.\n" +
                    "Isto não pode ser anulado automaticamente.\n" +
                    "Quando terminar, guarda a cidade num NOVO FICHEIRO antes de remover o mod."
                },

                // Usage instructions
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "Mostrar instruções" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.ShowUsage)), "Mostra notas rápidas abaixo." },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.UsageText)),
                    "<Painel da cidade>\n" +
                    "▪ Clique num segmento ou arraste para selecionar vários. Defina <Nova velocidade> e clique em <Aplicar>.\n" +
                    "▪ <Predefinições> (números em círculos) são imediatas, sem Aplicar.\n" +
                    "▪ <Repor> restaura os segmentos selecionados.\n" +
                    "▪ <Invisível>: botão tracejado mostra/oculta vias e caminhos ocultos.\n" +
                    "<Cidade inteira>\n" +
                    "▪ Escolha um grupo de vias e aplique a nova velocidade.\n" +
                    "▪ <Botões vermelhos>: vias, carris, água, caminhos ou Todos limpam os ajustes correspondentes.\n" +
                    "▪ <Separador Bicicletas>: Ajuste a velocidade das bicicletas nas ciclovias e vias partilhadas de toda a cidade. 100% = padrão do jogo; 200% duplica o limite.\n" +
                    "▪ <Ajustes individuais> nas ciclovias têm prioridade.\n" +
                    "▪ <Guarde a cidade> para manter as alterações ao carregar."
                },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.UsageText)), string.Empty },

                // About
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.NameText)), "Mod" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.NameText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.VersionText)), "Versão" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.VersionText)), string.Empty },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "Paradox Mods" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenParadox)), "Abre a página do autor no Paradox Mods." },

                // Debug
                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)), "Relatório de debug no registo" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.DebugReportToLog)),
                    "<Não é necessário para jogar normalmente.>\n" +
                    "Escreve um relatório único em Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)), "Relatório de mobiliário rodoviário" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadsideReportToLog)),
                    "<Não é necessário para jogar normalmente.>\n" +
                    "Regista um resumo do mobiliário gerado pelas estradas e dos candeeiros em Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)), "Relatório de tipos de estrada" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadPrefabReportToLog)),
                    "<Não é necessário para jogar normalmente.>\n" +
                    "Regista uma lista de tipos de estrada e das suas categorias de iluminação em Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)), "Diagnóstico de ajustes locais" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.RoadOverrideProbeToLog)),
                    "<Não é necessário para jogar normalmente.>\n" +
                    "Seleciona estradas com a ferramenta de velocidade, prime uma vez, edita essas estradas e prime novamente. Resultados em Logs/AllSpeedLimits.log."
                },

                { m_Setting.GetOptionLabelLocaleID(nameof(SpeedLimitsSetting.OpenLog)), "Abrir registo" },
                { m_Setting.GetOptionDescLocaleID(nameof(SpeedLimitsSetting.OpenLog)),
                    "Abre <Logs/AllSpeedLimits.log>. Se o ficheiro não existir, abre a pasta Logs." },
            };
        }

        public void Unload()
        {
        }
    }
}
