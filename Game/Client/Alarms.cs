using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using WormholeDrive.Game.Drive;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>The klaxons of drives whose cores are running away: each sounds from its drive, wherever the ship takes it.</summary>
internal sealed class Alarms(Session session, SoundBoard sounds)
{
    private const double Heard = 2.5; // seconds it goes on without word from the server
    private sealed class Ringing
    {
        public SoundBoard.Voice? Voice;
        public Entity? Drive;
        public double Until, TriedAt = double.NegativeInfinity;
        public Vector3D At;
        public double Left;
        public AlarmSound Sound = AlarmSounds.All[0];
    }

    private readonly Dictionary<string, Ringing> _all = new();

    public void Hear(AlarmNews news, double now)
    {
        if (news.Left is not { } left)
        {
            if (_all.Remove(news.Drive, out Ringing? over))
                over.Voice?.FadeOut(0.4f);
            return;
        }
        if (!_all.TryGetValue(news.Drive, out Ringing? one))
            _all[news.Drive] = one = new Ringing();
        (one.Until, one.At, one.Left) = (now + Heard, news.At, left);
        if (AlarmSounds.Find(news.Sound) is var chosen && chosen != one.Sound)
        {
            one.Voice?.FadeOut(0.1f);
            (one.Voice, one.Sound, one.TriedAt) = (null, chosen, double.NegativeInfinity);
        }
        if (one.Drive.Gone())
            one.Drive = session.GetEntitiesOfType<WormholeDriveComponent>().Where(e => !e.Gone() && (e.Data.GetWorldTransform().Position - (Vector3D)news.At).LengthSquared() < 60 * 60)
                .OrderBy(e => (e.Data.GetWorldTransform().Position - (Vector3D)news.At).LengthSquared()).FirstOrDefault();
    }

    public void Tick(double now, float volume)
    {
        foreach ((string id, Ringing one) in _all.ToList())
        {
            if (now > one.Until)
            {
                one.Voice?.FadeOut(0.4f);
                _all.Remove(id);
                continue;
            }
            if (one.Drive is { } drive && !drive.Gone())
                one.At = drive.Data.GetWorldTransform().Position;
            // Louder as the time runs out.
            float loud = (float)(0.55 + 0.45 * Math.Clamp(1 - one.Left / 60, 0, 1)) * volume;
            if (one.Voice == null && now - one.TriedAt > 2)
            {
                one.TriedAt = now;
                one.Voice = sounds.Play(one.Sound.Source, one.At, loud, loop: true, near: 12f, reach: 260f);
            }
            if (one.Voice == null)
                continue;
            one.Voice.Place = one.At;
            one.Voice.SetVolume(loud);
        }
    }

    public void Silence()
    {
        foreach (Ringing one in _all.Values)
            one.Voice?.FadeOut(0.1f);
        _all.Clear();
    }
}
