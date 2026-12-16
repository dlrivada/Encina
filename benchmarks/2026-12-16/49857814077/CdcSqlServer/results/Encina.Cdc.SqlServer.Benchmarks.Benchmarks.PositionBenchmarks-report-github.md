```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.861 ns | 0.0172 ns | 0.0009 ns |  0.49 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.829 ns | 1.3731 ns | 0.0753 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.424 ns | 2.3124 ns | 0.1267 ns |  1.27 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.627 ns | 2.5790 ns | 0.1414 ns |  1.14 |    0.02 | 0.0019 |      32 B |        1.33 |
