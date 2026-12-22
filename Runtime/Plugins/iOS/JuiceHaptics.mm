// Native side of JuiceIosHaptics.cs: plays one system haptic (Taptic Engine) per call.
// UIKit's feedback generators need no permission and follow the system "System Haptics" switch.
// iPads and phones without a Taptic Engine ignore the calls, so no capability check is needed here.
// Must run on the main thread: Unity's script thread is the main thread on iOS.

#import <UIKit/UIKit.h>

// Generators are kept alive between pulses: creating one per pulse adds latency on the first tap.
static UIImpactFeedbackGenerator *juiceLight;
static UIImpactFeedbackGenerator *juiceMedium;
static UIImpactFeedbackGenerator *juiceHeavy;
static UINotificationFeedbackGenerator *juiceNotification;
static UISelectionFeedbackGenerator *juiceSelection;

static void JuiceImpact(UIImpactFeedbackGenerator * __strong *generator, UIImpactFeedbackStyle style)
{
    if (*generator == nil) *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
    [*generator impactOccurred];
    [*generator prepare]; // keeps the engine warm for a second or two, so the next pulse of a streak is on time
}

static void JuiceNotify(UINotificationFeedbackType type)
{
    if (juiceNotification == nil) juiceNotification = [[UINotificationFeedbackGenerator alloc] init];
    [juiceNotification notificationOccurred:type];
}

extern "C" void WagenheimerJuicePlayHaptic(int kind)
{
    // Same order as the C# enum HapticKind: Light, Medium, Heavy, Success, Failure, Selection.
    switch (kind)
    {
        case 0: JuiceImpact(&juiceLight, UIImpactFeedbackStyleLight); break;
        case 1: JuiceImpact(&juiceMedium, UIImpactFeedbackStyleMedium); break;
        case 2: JuiceImpact(&juiceHeavy, UIImpactFeedbackStyleHeavy); break;
        case 3: JuiceNotify(UINotificationFeedbackTypeSuccess); break;
        case 4: JuiceNotify(UINotificationFeedbackTypeError); break;
        default:
            if (juiceSelection == nil) juiceSelection = [[UISelectionFeedbackGenerator alloc] init];
            [juiceSelection selectionChanged];
            [juiceSelection prepare];
            break;
    }
}
