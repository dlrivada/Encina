```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.830 ns | 0.2759 ns | 0.0151 ns |  0.53 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.469 ns | 0.9724 ns | 0.0533 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.230 ns | 1.6492 ns | 0.0904 ns |  1.22 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.547 ns | 3.2094 ns | 0.1759 ns |  1.02 |    0.05 | 0.0019 |      32 B |        1.33 |
