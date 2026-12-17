// Taptic feedback for Snack Jam. style: 0 light, 1 medium, 2 heavy impact; 3 success, 4 error notification.
#import <UIKit/UIKit.h>

extern "C" void SJHaptic(int style)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (style < 3)
        {
            UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
            [g impactOccurred];
        }
        else
        {
            UINotificationFeedbackGenerator *g = [[UINotificationFeedbackGenerator alloc] init];
            [g notificationOccurred:style == 3 ? UINotificationFeedbackTypeSuccess : UINotificationFeedbackTypeError];
        }
    });
}
