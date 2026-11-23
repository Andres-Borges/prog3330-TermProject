namespace Cca.Domain.Analysis;

// Created by Aden Hirdes on 2026-11-23

// TODO: Write docu comments.

public readonly record struct Ratio(double Numerator, double Denominator)
{
    public double? Value => Denominator == 0 ? null : Numerator / Denominator;
}