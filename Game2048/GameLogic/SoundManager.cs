using System;
using System.Windows;
using System.Windows.Media;

namespace Game2048
{
    // Н: Статический звуковой менеджер на базе MediaPlayer
    public static class SoundManager
    {
        // Н: Отдельные каналы для каждого типа звука (чтобы эффекты не обрывали друг друга)
        private static MediaPlayer _moveSound = new MediaPlayer();
        private static MediaPlayer _mergeSound = new MediaPlayer();
        private static MediaPlayer _winSound = new MediaPlayer();
        private static MediaPlayer _loseSound = new MediaPlayer();
        private static MediaPlayer _clickSound = new MediaPlayer();

        // Н: Предзагрузка .wav файлов из папки Sounds рядом с исполняемым файлом
        public static void Initialize()
        {
            try
            {
                _moveSound.Open(new Uri("pack://siteoforigin:,,,/Sounds/move.wav", UriKind.RelativeOrAbsolute));
                _mergeSound.Open(new Uri("pack://siteoforigin:,,,/Sounds/merge.wav", UriKind.RelativeOrAbsolute));
                _winSound.Open(new Uri("pack://siteoforigin:,,,/Sounds/win.wav", UriKind.RelativeOrAbsolute));
                _loseSound.Open(new Uri("pack://siteoforigin:,,,/Sounds/lose.wav", UriKind.RelativeOrAbsolute));
                _clickSound.Open(new Uri("pack://siteoforigin:,,,/Sounds/click.wav", UriKind.RelativeOrAbsolute));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Ошибка загрузки звука: " + ex.Message);
            }
        }

        // Н: Сбрасывает звук в начало (00:00) и сразу воспроизводит
        private static void Play(MediaPlayer player)
        {
            if (player != null && player.Source != null)
            {
                player.Position = TimeSpan.Zero;
                player.Play();
            }
        }

        public static void PlayMove() => Play(_moveSound);
        public static void PlayMerge() => Play(_mergeSound);
        public static void PlayClick() => Play(_clickSound);

        // Н: При победе и поражении останавливаем звуки хода и слияния, чтобы не было наложения
        public static void PlayWin()
        {
            _moveSound.Stop(); _mergeSound.Stop();
            Play(_winSound);
        }
        public static void PlayLose()
        {
            _moveSound.Stop(); _mergeSound.Stop();
            Play(_loseSound);
        }
    }
}