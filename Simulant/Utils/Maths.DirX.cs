using System.Numerics;

namespace Simulant.Utils
{
    public static partial class Maths
    {
        public static int RadToDir2(this double rad) => rad.RadToDir(2);
        public static int RadToDir3(this double rad) => rad.RadToDir(3);
        public static int RadToDir4(this double rad) => rad.RadToDir(4);
        public static int RadToDir5(this double rad) => rad.RadToDir(5);
        public static int RadToDir6(this double rad) => rad.RadToDir(6);
        public static int RadToDir8(this double rad) => rad.RadToDir(8);
        public static int RadToDir12(this double rad) => rad.RadToDir(12);
        public static int RadToDir16(this double rad) => rad.RadToDir(16);
        public static int RadToDirN2(this double rad) => rad.RadToDir(-2);
        public static int RadToDirN3(this double rad) => rad.RadToDir(-3);
        public static int RadToDirN4(this double rad) => rad.RadToDir(-4);
        public static int RadToDirN5(this double rad) => rad.RadToDir(-5);
        public static int RadToDirN6(this double rad) => rad.RadToDir(-6);
        public static int RadToDirN8(this double rad) => rad.RadToDir(-8);
        public static int RadToDirN12(this double rad) => rad.RadToDir(-12);
        public static int RadToDirN16(this double rad) => rad.RadToDir(-16);

        public static int RadToDir2(this float rad) => rad.RadToDir(2);
        public static int RadToDir3(this float rad) => rad.RadToDir(3);
        public static int RadToDir4(this float rad) => rad.RadToDir(4);
        public static int RadToDir5(this float rad) => rad.RadToDir(5);
        public static int RadToDir6(this float rad) => rad.RadToDir(6);
        public static int RadToDir8(this float rad) => rad.RadToDir(8);
        public static int RadToDir12(this float rad) => rad.RadToDir(12);
        public static int RadToDir16(this float rad) => rad.RadToDir(16);
        public static int RadToDirN2(this float rad) => rad.RadToDir(-2);
        public static int RadToDirN3(this float rad) => rad.RadToDir(-3);
        public static int RadToDirN4(this float rad) => rad.RadToDir(-4);
        public static int RadToDirN5(this float rad) => rad.RadToDir(-5);
        public static int RadToDirN6(this float rad) => rad.RadToDir(-6);
        public static int RadToDirN8(this float rad) => rad.RadToDir(-8);
        public static int RadToDirN12(this float rad) => rad.RadToDir(-12);
        public static int RadToDirN16(this float rad) => rad.RadToDir(-16);

        public static double Dir2ToRad(this int dir) => dir.DirToRad(2);
        public static double Dir3ToRad(this int dir) => dir.DirToRad(3);
        public static double Dir4ToRad(this int dir) => dir.DirToRad(4);
        public static double Dir5ToRad(this int dir) => dir.DirToRad(5);
        public static double Dir6ToRad(this int dir) => dir.DirToRad(6);
        public static double Dir8ToRad(this int dir) => dir.DirToRad(8);
        public static double Dir12ToRad(this int dir) => dir.DirToRad(12);
        public static double Dir16ToRad(this int dir) => dir.DirToRad(16);
        public static double DirN2ToRad(this int dir) => dir.DirToRad(-2);
        public static double DirN3ToRad(this int dir) => dir.DirToRad(-3);
        public static double DirN4ToRad(this int dir) => dir.DirToRad(-4);
        public static double DirN5ToRad(this int dir) => dir.DirToRad(-5);
        public static double DirN6ToRad(this int dir) => dir.DirToRad(-6);
        public static double DirN8ToRad(this int dir) => dir.DirToRad(-8);
        public static double DirN12ToRad(this int dir) => dir.DirToRad(-12);
        public static double DirN16ToRad(this int dir) => dir.DirToRad(-16);

        public static Vector2 PolarDir2(double length, double dir) => PolarDir(length, dir, 2);
        public static Vector2 PolarDir3(double length, double dir) => PolarDir(length, dir, 3);
        public static Vector2 PolarDir4(double length, double dir) => PolarDir(length, dir, 4);
        public static Vector2 PolarDir5(double length, double dir) => PolarDir(length, dir, 5);
        public static Vector2 PolarDir6(double length, double dir) => PolarDir(length, dir, 6);
        public static Vector2 PolarDir8(double length, double dir) => PolarDir(length, dir, 8);
        public static Vector2 PolarDir12(double length, double dir) => PolarDir(length, dir, 12);
        public static Vector2 PolarDir16(double length, double dir) => PolarDir(length, dir, 16);
        public static Vector2 PolarDirN2(double length, double dir) => PolarDir(length, dir, -2);
        public static Vector2 PolarDirN3(double length, double dir) => PolarDir(length, dir, -3);
        public static Vector2 PolarDirN4(double length, double dir) => PolarDir(length, dir, -4);
        public static Vector2 PolarDirN5(double length, double dir) => PolarDir(length, dir, -5);
        public static Vector2 PolarDirN6(double length, double dir) => PolarDir(length, dir, -6);
        public static Vector2 PolarDirN8(double length, double dir) => PolarDir(length, dir, -8);
        public static Vector2 PolarDirN12(double length, double dir) => PolarDir(length, dir, -12);
        public static Vector2 PolarDirN16(double length, double dir) => PolarDir(length, dir, -16);
    }
}
