```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.56 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.426 ns | 0.2064 ns | 0.0113 ns |  0.41 |      - |         - |        0.00 |
| CreatePosition   | 5.929 ns | 0.3029 ns | 0.0166 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.769 ns | 0.5371 ns | 0.0294 ns |  1.31 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.288 ns | 0.3416 ns | 0.0187 ns |  1.40 | 0.0004 |      32 B |        1.33 |
