```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.406 ns | 0.0405 ns | 0.0022 ns |  0.40 |      - |         - |        0.00 |
| CreatePosition   | 6.003 ns | 1.0876 ns | 0.0596 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 5.936 ns | 0.8953 ns | 0.0491 ns |  0.99 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 6.929 ns | 0.7042 ns | 0.0386 ns |  1.15 | 0.0004 |      32 B |        1.33 |
