```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.884 ns | 0.1468 ns | 0.0080 ns |  0.49 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.843 ns | 1.7597 ns | 0.0965 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.080 ns | 4.6610 ns | 0.2555 ns |  1.32 |    0.06 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 4.628 ns | 0.3880 ns | 0.0213 ns |  1.20 |    0.03 | 0.0019 |      32 B |        1.33 |
