using System.Numerics;
using RadiationLab.Core;

int passed = 0;
void Check(bool valid, string name)
{
    if (!valid) throw new Exception("FAIL: " + name);
    Console.WriteLine("PASS: " + name); passed++;
}
bool Near(double a, double b, double tolerance = 0.0001) => Math.Abs(a-b) < tolerance;
Particle Shot(Vector3 start, Vector3 velocity) => new Particle { Position = start, Velocity = velocity, Weight = 1, Lifetime = 30, ChargeToMass = 1 };
SimulationWorld Empty()
{
    var world = new SimulationWorld(); world.Emitter.Enabled = false; return world;
}
void Advance(SimulationWorld world, float seconds)
{
    for (int i = 0; i < (int)Math.Round(seconds / SimulationWorld.FixedStep); i++) world.Step(SimulationWorld.FixedStep);
}

Check(Near(ParticlePhysics.Flux(100,2)/ParticlePhysics.Flux(100,4),4),"Inverse-square flux");
Check(Near(ParticlePhysics.Transmission(.7f,2,3),Math.Exp(-4.2)),"Beer-Lambert transmission");
var velocity = new Vector3(7,2,-1); float initialSpeed = velocity.Length();
for (int i = 0; i < 12000; i++) velocity = ParticlePhysics.RotateVelocity(velocity,new Vector3(0,3,0),1,1f/120);
Check(Near(velocity.Length(),initialSpeed,.002),"Boris conserves speed over 100 seconds");
var positive = ParticlePhysics.RotateVelocity(Vector3.UnitX,Vector3.UnitY,1,.01f);
var negative = ParticlePhysics.RotateVelocity(Vector3.UnitX,Vector3.UnitY,-1,.01f);
Check(positive.Z > 0 && negative.Z < 0,"Opposite charges bend in opposite directions");
Check(ParticlePhysics.RotateVelocity(velocity,Vector3.One,0,.01f)==velocity,"Neutral particle ignores magnetic field");
var wall = ScenarioCatalog.CreateBody(BodyKind.Absorber,Vector3.Zero); wall.Size = new Vector3(2,3,4);
Check(ParticlePhysics.Intersect(wall,new Vector3(-3,0,0),new Vector3(3,0,0),out var hit) && Near((hit.Exit-hit.Enter)*6,2),"Exact material path length");
wall.Yaw = (float)Math.PI/4;
Check(ParticlePhysics.Intersect(wall,new Vector3(-3,0,0),new Vector3(3,0,0),out hit) && Near((hit.Exit-hit.Enter)*6,Math.Sqrt(8),.001),"Oblique material path length");
var graphite = ScenarioCatalog.CreateBody(BodyKind.Graphite,Vector3.Zero);
Check(ParticlePhysics.Intersect(graphite,new Vector3(-1,0,0),new Vector3(1,0,0),out hit) && Near((hit.Exit-hit.Enter)*2,.8,.001),"Graphite rod has a round cross section");
Check(!ParticlePhysics.Intersect(graphite,new Vector3(.35f,0,.35f),new Vector3(.35f,0,.5f),out hit),"Graphite rod has no invisible box corners");
Check(ParticlePhysics.Intersect(graphite,new Vector3(0,2,0),new Vector3(0,-2,0),out hit) && Near((hit.Exit-hit.Enter)*4,3,.001),"Graphite rod caps match its height");
var world = Empty(); var shield = ScenarioCatalog.CreateBody(BodyKind.Shield,Vector3.Zero); shield.Size = new Vector3(.01f,4,4); world.AddBody(shield);
world.Inject(Shot(new Vector3(-1,0,0),new Vector3(100,0,0))); Advance(world,.1f);
Check(world.ParticleCount==0 && Near(shield.Dose,1),"Swept collision catches thin shield");
world = Empty(); var mirror = ScenarioCatalog.CreateBody(BodyKind.Mirror,Vector3.Zero); mirror.Yaw = (float)Math.PI/4; world.AddBody(mirror);
world.Inject(Shot(new Vector3(-1,0,0),new Vector3(10,0,0))); Advance(world,.2f);
Check(world.ParticleCount==1 && world.GetParticle(0).Velocity.Z > 9.99f,"45 degree mirror turns beam by 90 degrees");
world = Empty(); wall = ScenarioCatalog.CreateBody(BodyKind.Absorber,Vector3.Zero); wall.Size = new Vector3(2,4,4); wall.Density = 1.3f; world.AddBody(wall);
world.Inject(Shot(new Vector3(-2,0,0),new Vector3(10,0,0))); Advance(world,.4f);
Check(Near(world.GetParticle(0).Weight,Math.Exp(-.65*1.3*2),.0001),"Attenuation independent of step subdivision");
world = Empty(); var gas = ScenarioCatalog.CreateBody(BodyKind.Moderator,Vector3.Zero); world.AddBody(gas);
world.Inject(Shot(new Vector3(-.5f,0,0),new Vector3(10,0,0))); Advance(world,.2f);
Check(world.GetParticle(0).Velocity.Length()<6 && Near(world.GetParticle(0).Weight,1),"Moderator reduces speed without deleting particle weight");
world = Empty(); var probe = ScenarioCatalog.CreateBody(BodyKind.Dosimeter,Vector3.Zero); world.AddBody(probe);
world.Inject(Shot(new Vector3(-1,0,0),new Vector3(10,0,0))); Advance(world,.2f);
Check(probe.Dose>0 && Near(world.GetParticle(0).Weight,1),"Probe measures without blocking");
world = Empty(); var shortLived = Shot(Vector3.Zero,Vector3.UnitX); shortLived.Lifetime=.1f; world.Inject(shortLived); Advance(world,.2f);
Check(world.ParticleCount==0,"Lifetime expires");
world = Empty(); for (int i=0;i<SimulationWorld.Capacity+10;i++) world.Inject(Shot(Vector3.Zero,Vector3.UnitX));
Check(world.ParticleCount==SimulationWorld.Capacity && world.CapacityDrops==10,"Particle pool stays bounded");
world = ScenarioCatalog.Create(1);
Check(world.Bodies.Count(b=>b.Kind==BodyKind.Magnet)==3 && world.Bodies.Count(b=>b.Kind==BodyKind.Magnet && b.Enabled)==1,"Scenario 2 starts with one of three magnets active");
Advance(world,8);
var chamber = world.Bodies.First(b=>b.Kind==BodyKind.Dosimeter);
Console.WriteLine("Chamber dose: " + chamber.Dose);
Check(chamber.Dose>1,"Reflected and curved beam reaches chamber");
world = ScenarioCatalog.Create(1);
world.Bodies.First(b=>b.Kind==BodyKind.Magnet && b.Enabled).Enabled = false;
world.RebuildIndex(); Advance(world,8);
Check(world.Bodies.First(b=>b.Kind==BodyKind.Dosimeter).Dose==0,"Chamber stays dark when routing magnet is off");
world = ScenarioCatalog.Create(1);
world.Bodies.First(b=>b.Kind==BodyKind.Mirror).Enabled = false;
world.RebuildIndex(); Advance(world,8);
Check(world.Bodies.First(b=>b.Kind==BodyKind.Dosimeter).Dose==0,"Chamber stays dark without mirror");
world = ScenarioCatalog.Create(2); Advance(world,16);
var rod = world.Bodies.First(b=>b.Kind==BodyKind.Graphite);
Console.WriteLine("Graphite dose: " + rod.Dose + ", reserve: " + rod.Reserve);
Check(rod.Activated && Enumerable.Range(0,world.ParticleCount).Any(i=>world.GetParticle(i).Secondary),"Graphite emits secondary particles after exposure");
Check(rod.Reserve>=0 && rod.Reserve<=rod.Dose,"Secondary emission spends deposited energy");
world = ScenarioCatalog.Create(0); Advance(world,2);
var lifetimes = Enumerable.Range(0,world.ParticleCount).Select(i=>world.GetParticle(i).Lifetime).ToArray();
Check(lifetimes.Max()-lifetimes.Min()>1,"Particle lifetimes vary");
world.ClearDose(); Check(world.Bodies.All(b=>b.Dose==0 && !b.Activated),"Dose reset clears activation");
world = Empty();
var disabled = ScenarioCatalog.CreateBody(BodyKind.Shield,Vector3.Zero); disabled.Enabled=false; world.AddBody(disabled);
world.Inject(Shot(new Vector3(-1,0,0),new Vector3(10,0,0))); Advance(world,.2f);
Check(world.ParticleCount==1 && Near(disabled.Dose,0),"Disabled objects do not interact");
disabled.Enabled=true; disabled.Position=new Vector3(2,0,0); world.RebuildIndex(); Advance(world,.2f);
Check(world.ParticleCount==0,"Moving an object updates collision index");
world = Empty();
var custom = ScenarioCatalog.CreateBody(BodyKind.Moderator,Vector3.Zero); custom.Interaction=new TestInteraction(); world.AddBody(custom);
world.Inject(Shot(new Vector3(-.5f,0,0),Vector3.UnitX)); Advance(world,.1f);
Check(custom.Dose>0,"New interaction plugs in without kernel changes");
Console.WriteLine($"{passed} checks passed.");

sealed class TestInteraction : ParticleInteraction
{
    public override void CrossVolume(SimulationBody body, ref Particle particle, float distance) => body.Dose += distance;
}
