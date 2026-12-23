```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.406 ns | 0.0493 ns | 0.0027 ns |  0.42 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.757 ns | 1.4455 ns | 0.0792 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.783 ns | 0.3391 ns | 0.0186 ns |  1.18 |    0.01 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.152 ns | 2.1420 ns | 0.1174 ns |  1.42 |    0.02 | 0.0004 |      32 B |        1.33 |
