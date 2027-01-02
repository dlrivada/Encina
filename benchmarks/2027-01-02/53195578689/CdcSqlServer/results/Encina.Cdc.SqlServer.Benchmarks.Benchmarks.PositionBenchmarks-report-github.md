```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.402 ns | 0.0890 ns | 0.0049 ns |  0.55 |      - |         - |        0.00 |
| CreatePosition   | 4.404 ns | 0.3034 ns | 0.0166 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.523 ns | 0.4115 ns | 0.0226 ns |  1.48 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 5.195 ns | 1.3405 ns | 0.0735 ns |  1.18 | 0.0004 |      32 B |        1.33 |
