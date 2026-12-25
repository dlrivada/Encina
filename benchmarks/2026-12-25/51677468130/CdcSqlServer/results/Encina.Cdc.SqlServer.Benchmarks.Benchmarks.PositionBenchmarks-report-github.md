```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.864 ns | 0.0063 ns | 0.0086 ns |  0.50 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.699 ns | 0.0929 ns | 0.1361 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.203 ns | 0.0443 ns | 0.0607 ns |  1.26 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.400 ns | 0.0991 ns | 0.1484 ns |  1.12 |    0.04 | 0.0019 |      32 B |        1.33 |
