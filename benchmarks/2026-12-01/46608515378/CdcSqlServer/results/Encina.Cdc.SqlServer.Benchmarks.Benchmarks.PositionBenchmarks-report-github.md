```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.882 ns | 0.0494 ns | 0.0027 ns |  0.49 |      - |         - |        0.00 |
| CreatePosition   | 5.829 ns | 0.7797 ns | 0.0427 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.414 ns | 1.4871 ns | 0.0815 ns |  1.27 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.744 ns | 1.1391 ns | 0.0624 ns |  1.16 | 0.0019 |      32 B |        1.33 |
