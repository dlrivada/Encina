```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.014 ns | 0.0122 ns | 0.0179 ns |  0.43 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.676 ns | 0.0327 ns | 0.0459 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.962 ns | 0.0322 ns | 0.0451 ns |  1.28 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.535 ns | 0.0430 ns | 0.0603 ns |  1.18 |    0.02 | 0.0019 |      32 B |        1.33 |
