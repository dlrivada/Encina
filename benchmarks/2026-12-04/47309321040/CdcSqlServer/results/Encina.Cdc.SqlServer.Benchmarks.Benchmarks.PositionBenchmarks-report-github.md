```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.496 ns | 0.1495 ns | 0.0082 ns |  0.53 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.719 ns | 0.6229 ns | 0.0341 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.134 ns | 2.5724 ns | 0.1410 ns |  1.51 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.615 ns | 0.3782 ns | 0.0207 ns |  1.19 |    0.01 | 0.0019 |      32 B |        1.33 |
