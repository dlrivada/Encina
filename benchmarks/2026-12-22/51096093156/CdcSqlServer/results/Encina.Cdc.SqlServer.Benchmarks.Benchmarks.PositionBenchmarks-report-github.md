```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.870 ns | 0.2867 ns | 0.0157 ns |  0.47 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 6.090 ns | 2.2842 ns | 0.1252 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.566 ns | 2.3893 ns | 0.1310 ns |  1.24 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.716 ns | 2.2267 ns | 0.1221 ns |  1.10 |    0.03 | 0.0019 |      32 B |        1.33 |
