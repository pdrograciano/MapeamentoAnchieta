#import <CoreMotion/CoreMotion.h>

static CMMotionManager *manager;

extern "C" int CampusMotionStart()
{
    if (!manager) manager = [CMMotionManager new];
    if (!manager.deviceMotionAvailable ||
        !([CMMotionManager availableAttitudeReferenceFrames] & CMAttitudeReferenceFrameXTrueNorthZVertical))
        return 0;
    manager.deviceMotionUpdateInterval = 1.0 / 50.0;
    [manager startDeviceMotionUpdatesUsingReferenceFrame:CMAttitudeReferenceFrameXTrueNorthZVertical];
    return 1;
}

extern "C" int CampusMotionView(float *view)
{
    CMDeviceMotion *motion = manager.deviceMotion;
    if (!motion) return 0;
    CMRotationMatrix r = motion.attitude.rotationMatrix;
    // Reference coordinates are North, West, Up. Convert to East, Up, North.
    view[0] = r.m32;
    view[1] = -r.m33;
    view[2] = -r.m31;
    view[3] = -r.m22;
    view[4] = r.m23;
    view[5] = r.m21;
    return 1;
}

extern "C" void CampusMotionStop()
{
    [manager stopDeviceMotionUpdates];
}
