```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.408 ns | 0.0283 ns | 0.0016 ns |  0.35 |      - |         - |        0.00 |
| CreatePosition   | 6.789 ns | 0.4607 ns | 0.0253 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.848 ns | 0.3355 ns | 0.0184 ns |  1.01 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.383 ns | 0.4430 ns | 0.0243 ns |  1.23 | 0.0004 |      32 B |        1.33 |
