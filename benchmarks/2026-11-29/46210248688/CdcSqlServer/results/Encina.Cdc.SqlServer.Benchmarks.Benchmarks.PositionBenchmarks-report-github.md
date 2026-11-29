```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.067 ns | 0.0056 ns | 0.0082 ns |  0.21 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.141 ns | 0.1767 ns | 0.2645 ns |  1.00 |    0.07 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.327 ns | 0.2781 ns | 0.3899 ns |  1.23 |    0.10 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.647 ns | 0.1475 ns | 0.2068 ns |  1.10 |    0.07 | 0.0019 |      32 B |        1.33 |
