```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.845 ns | 0.4219 ns | 0.0231 ns |  0.44 |    0.04 |      - |         - |        0.00 |
| CreatePosition   | 4.211 ns | 8.2975 ns | 0.4548 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.936 ns | 2.3321 ns | 0.1278 ns |  1.18 |    0.11 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.732 ns | 0.7265 ns | 0.0398 ns |  0.89 |    0.08 | 0.0019 |      32 B |        1.33 |
