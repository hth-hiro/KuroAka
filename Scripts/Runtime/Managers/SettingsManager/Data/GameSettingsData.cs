using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class GameSettingsData
    {
        [SerializeField] private GraphicsSettingsData m_graphics = new GraphicsSettingsData();
        [SerializeField] private AudioSettingsData m_audio = new AudioSettingsData();
        [SerializeField] private PlaySettingsData m_play = new PlaySettingsData();
        [SerializeField] private ControlSettingsData m_control = new ControlSettingsData();

        public GraphicsSettingsData Graphics
        {
            get
            {
                if (m_graphics == null)
                {
                    m_graphics = new GraphicsSettingsData();
                }

                return m_graphics;
            }
            set
            {
                m_graphics = value ?? new GraphicsSettingsData();
            }
        }

        public AudioSettingsData Audio
        {
            get
            {
                if (m_audio == null)
                {
                    m_audio = new AudioSettingsData();
                }

                return m_audio;
            }
            set
            {
                m_audio = value ?? new AudioSettingsData();
            }
        }

        public PlaySettingsData Play
        {
            get
            {
                if (m_play == null)
                {
                    m_play = new PlaySettingsData();
                }

                return m_play;
            }
            set
            {
                m_play = value ?? new PlaySettingsData();
            }
        }

        public ControlSettingsData Control
        {
            get
            {
                if (m_control == null)
                {
                    m_control = new ControlSettingsData();
                }

                return m_control;
            }
            set
            {
                m_control = value ?? new ControlSettingsData();
            }
        }
    }
}
