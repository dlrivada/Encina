```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  1.307 ns | 0.0087 ns | 0.0131 ns |  0.21 |    0.01 |      - |         - |        0.00 |
| CreatePosition   |  6.085 ns | 0.1310 ns | 0.1879 ns |  1.00 |    0.04 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 15.291 ns | 0.5853 ns | 0.8761 ns |  2.52 |    0.16 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 16.823 ns | 0.7420 ns | 1.0876 ns |  2.77 |    0.20 | 0.0019 |      32 B |        1.33 |
