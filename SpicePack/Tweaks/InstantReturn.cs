using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Threading.Tasks;

namespace ComplexTweaks.Tweaks;

public partial class InstantReturn : Tweak {
    public override string Name => "Quick Return";
    public override string Description => "Bypass return's cast and recast time.";

    public override void OnEnable() => IAddonLifecycle.Get().RegisterListener(AddonEvent.PostSetup, "SelectYesno", HandleReturn);
    public override void OnDisable() => IAddonLifecycle.Get().UnregisterListener(HandleReturn);

    [AddressHook<AgentReturn>(nameof(AgentReturn.MemberFunctionPointers.Return))]
    private unsafe void AgentReturn_Return(AgentReturn* agent) {
        var dead = IObjectTable.Get().LocalPlayer?.IsDead ?? false;
        if (!dead && ActionManager.Instance()->GetActionStatus(ActionType.GeneralAction, 6) != 0 || GameMain.IsInPvPInstance()) {
            AgentReturn_ReturnHook.Original(agent);
            return;
        }
        Svc.Automation.Start(new Return(dead));
    }

    private unsafe void HandleReturn(AddonEvent type, AddonArgs args) {
        var agent = AgentModule.Instance()->GetAgentByInternalId(AgentId.Return);
        if (agent is null || agent->AddonId != args.Addon.Id) return;

        args.ReceiveEvent(AtkEventType.ButtonClick, 0);
    }

    private sealed class Return(bool dead) : TaskBase {
        protected override async Task Execute() {
            if (dead)
                await ReturnToHomepoint();
            await DisbandParty();
            if (!dead)
                GameMain.ExecuteCommand(CommandFlag.InstantReturn.Value);
        }
    }
}
