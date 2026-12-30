```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.865 ns | 0.1731 ns | 0.0095 ns |  0.51 |      - |         - |        0.00 |
| CreatePosition   | 5.600 ns | 0.5821 ns | 0.0319 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.215 ns | 0.8012 ns | 0.0439 ns |  1.29 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.549 ns | 0.2895 ns | 0.0159 ns |  1.35 | 0.0019 |      32 B |        1.33 |
