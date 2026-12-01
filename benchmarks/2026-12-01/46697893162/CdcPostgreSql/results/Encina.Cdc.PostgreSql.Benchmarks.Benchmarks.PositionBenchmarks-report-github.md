```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 3.216 ns | 0.0994 ns | 0.0054 ns |  0.51 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 6.346 ns | 0.0778 ns | 0.0043 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.046 ns | 3.3168 ns | 0.1818 ns |  1.27 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.947 ns | 2.0240 ns | 0.1109 ns |  1.25 |    0.02 | 0.0019 |      32 B |        1.33 |
