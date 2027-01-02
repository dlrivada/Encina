```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.893 ns | 0.3616 ns | 0.0198 ns |  0.51 |      - |         - |        0.00 |
| CreatePosition   | 5.618 ns | 0.5971 ns | 0.0327 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.157 ns | 0.6185 ns | 0.0339 ns |  1.27 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 8.345 ns | 0.8166 ns | 0.0448 ns |  1.49 | 0.0019 |      32 B |        1.33 |
