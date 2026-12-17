```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.501 ns | 0.1435 ns | 0.0079 ns |  0.51 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.874 ns | 0.0858 ns | 0.0047 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.385 ns | 2.6963 ns | 0.1478 ns |  1.31 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.682 ns | 7.9898 ns | 0.4379 ns |  1.37 |    0.08 | 0.0019 |      32 B |        1.33 |
