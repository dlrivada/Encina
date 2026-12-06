```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.912 ns | 0.0130 ns | 0.0186 ns |  0.54 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.535 ns | 0.0578 ns | 0.0865 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.626 ns | 0.0784 ns | 0.1173 ns |  1.31 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.525 ns | 0.0609 ns | 0.0912 ns |  1.00 |    0.03 | 0.0019 |      32 B |        1.33 |
