using System;
using System.Windows.Media;

namespace Game2048
{
    public static class SoundManager
    {
        private static MediaPlayer _moveSound = new MediaPlayer();
        private static MediaPlayer _mergeSound = new MediaPlayer();
        private static MediaPlayer _winSound = new MediaPlayer();
        private static MediaPlayer _loseSound = new MediaPlayer();
        private static MediaPlayer _clickSound = new MediaPlayer();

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
        public static void PlayWin() => Play(_winSound);
        public static void PlayLose() => Play(_loseSound);
    }
}