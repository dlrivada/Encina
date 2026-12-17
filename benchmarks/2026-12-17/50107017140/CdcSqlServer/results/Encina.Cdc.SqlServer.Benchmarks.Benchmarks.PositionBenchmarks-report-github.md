```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.420 ns | 3.7548 ns | 0.2058 ns |  0.41 |    0.03 |      - |         - |        0.00 |
| CreatePosition   | 5.918 ns | 0.9562 ns | 0.0524 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.857 ns | 5.3919 ns | 0.2955 ns |  1.33 |    0.04 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 7.269 ns | 3.7001 ns | 0.2028 ns |  1.23 |    0.03 | 0.0004 |      32 B |        1.33 |
