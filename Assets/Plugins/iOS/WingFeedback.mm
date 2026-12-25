#import <UIKit/UIKit.h>

// Unity invokes this on its main thread. Keep the generators between impacts.
extern "C" void WingImpact(int weight, float strength)
{
    static UIImpactFeedbackGenerator *motors[3];
    if (!motors[weight])
        motors[weight] = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)weight];
    [motors[weight] impactOccurredWithIntensity:strength];
}
