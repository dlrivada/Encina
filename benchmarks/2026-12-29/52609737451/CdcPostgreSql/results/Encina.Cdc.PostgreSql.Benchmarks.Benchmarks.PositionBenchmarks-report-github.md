```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 3.223 ns | 0.2262 ns | 0.0124 ns |  0.51 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 6.349 ns | 3.1051 ns | 0.1702 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.481 ns | 3.2734 ns | 0.1794 ns |  1.34 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 8.183 ns | 1.0800 ns | 0.0592 ns |  1.29 |    0.03 | 0.0019 |      32 B |        1.33 |
