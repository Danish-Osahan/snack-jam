// Apple's App Tracking Transparency prompt, for Ads.cs. The answer doesn't matter to the game: ads load either way,
// personalised only if the player allows it.
#import <AppTrackingTransparency/AppTrackingTransparency.h>

typedef void (*TrackDone)(int status);

extern "C" void SnackJamRequestTracking(TrackDone done)
{
    if (@available(iOS 14, *)) {
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
            dispatch_async(dispatch_get_main_queue(), ^{ done((int)status); });
        }];
    } else {
        done(3);
    }
}
