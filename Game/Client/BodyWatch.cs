using System.Reflection;
using Keen.Game2.Client.WorldObjects.Character;
using Keen.Game2.Simulation.WorldObjects.Characters;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Physics.Character;
using SE2Core;

namespace WormholeDrive.Game.Client;

/// <summary>
/// For #86 (the player's body looks broken after a trip): watches, in this player's game only, how the game draws the player on foot
/// for half a minute after each move through a wormhole, and says in the log when it goes wrong. Nothing is changed. The body seen in
/// third person is the pose of the character's ragdoll (CharacterThirdPersonAnimatorStrategyComponent.OnRagdollPosePublished), its
/// legs placed by the feet IK, whose averages are running totals (MovingAverage) that a single bad number would spoil for good.
/// </summary>
internal sealed class BodyWatch
{
    private const double Watch = 30;      // seconds after a move
    private const double Every = 1;       // seconds between lines while all is well (the first ten seconds only)
    private const double Far = 3;         // metres from the person that no part of the ragdoll reaches
    private static readonly PropertyInfo? Descent = Type.GetType("Keen.VRage.Animation.Client.IK.RiggingFeetIKBaseComponent, VRage.Animation.Client")?.GetProperty("CurrentDescent");

    private double _movedAt = double.NegativeInfinity, _toldAt = double.NegativeInfinity;
    private bool _wrongTold, _failed;

    /// <summary>The player and what they followed were moved through a wormhole just now.</summary>
    public void Moved(double now)
    {
        _movedAt = now;
        _toldAt = double.NegativeInfinity;
        _wrongTold = false;
    }

    /// <summary>Once a frame.</summary>
    /// <param name="me">What the player's view follows: the person, on foot.</param>
    public void Tick(Entity? me, double now)
    {
        double since = now - _movedAt;
        if (_failed || since > Watch || me == null || me.Gone() || me.TryGet<CharacterComponent>() == null)
            return;
        try
        {
            Look(me, now, since);
        }
        catch (Exception ex)
        {
            _failed = true;
            Log.Write($"Body watch: can't look at the player's body here, so it stops: {ex.Message}");
        }
    }

    private void Look(Entity me, double now, double since)
    {
        WorldTransform at = me.Data.GetWorldTransform();
        string state = me.Data.TryGet(out CharacterPhysicsState physics) ? $"{physics.State}{(physics.Supported ? "" : ", unsupported")}" : "no physics state";
        double descent = Descent != null && me.Components.FirstOrDefault(c => Descent.DeclaringType!.IsInstanceOfType(c)) is { } ik && Descent.GetValue(ik) is float d ? d : double.NegativeZero;
        string feet = descent is 0 && double.IsNegative(descent) ? "feet IK not found" : $"feet IK lowers it by {descent:0.000} m";
        string ragdoll = "no ragdoll";
        double furthest = 0;
        bool broken = !double.IsFinite(descent) || !at.Position.IsValid() || !float.IsFinite(at.Orientation.W + at.Orientation.X + at.Orientation.Y + at.Orientation.Z);
        if (me.TryGet<CharacterRagdollComponent>() is { IsRagdollCreated: true } body)
        {
            int bodies = body.GetRagdollActiveBodiesCount();
            for (int i = 0; i < bodies; i++)
            {
                Vector3D part = body.GetRagdollBodyTransform(i).Position;
                double off = part.IsValid() ? (part - at.Position).Length() : double.PositiveInfinity;
                furthest = Math.Max(furthest, off);
            }
            ragdoll = $"ragdoll {body.TargetState}, {bodies} parts active, the furthest {furthest:0.00} m from the person";
            broken |= furthest > Far;
        }
        if (broken && !_wrongTold)
        {
            _wrongTold = true;
            Log.Write($"Body watch: {since:0.0} s after the move the player's body is drawn wrong: {ragdoll}; {feet}; {state}.");
        }
        else if (since < 10 && now - _toldAt >= Every || since + Every > Watch && now - _toldAt >= Watch / 3)
        {
            _toldAt = now;
            Log.Write($"Body watch: {since:0.0} s after the move: {ragdoll}; {feet}; {state}.");
        }
    }
}
