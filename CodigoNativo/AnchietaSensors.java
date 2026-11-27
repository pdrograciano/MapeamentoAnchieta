package br.edu.mapeamento;

import android.content.Context;
import android.hardware.GeomagneticField;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;

public final class AnchietaSensors implements SensorEventListener {
    private final SensorManager manager;
    private final Sensor rotation;
    private final float[] matrix = new float[9];
    private boolean ready;

    public AnchietaSensors(Context context) {
        manager = (SensorManager) context.getSystemService(Context.SENSOR_SERVICE);
        rotation = manager.getDefaultSensor(Sensor.TYPE_ROTATION_VECTOR);
    }

    public synchronized boolean start() {
        ready = false;
        return rotation != null && manager.registerListener(this, rotation, SensorManager.SENSOR_DELAY_GAME);
    }

    public synchronized void stop() {
        manager.unregisterListener(this);
        ready = false;
    }

    public synchronized void onSensorChanged(SensorEvent event) {
        SensorManager.getRotationMatrixFromVector(matrix, event.values);
        ready = true;
    }

    public void onAccuracyChanged(Sensor sensor, int accuracy) {}

    public synchronized float[] view() {
        if (!ready) return null;
        // Unity axes: east, up, north. Camera looks along the phone's -Z.
        return new float[] {-matrix[2], -matrix[8], -matrix[5], matrix[1], matrix[7], matrix[4]};
    }

    public static float declination(float latitude, float longitude, float altitude) {
        return new GeomagneticField(latitude, longitude, altitude, System.currentTimeMillis()).getDeclination();
    }
}
