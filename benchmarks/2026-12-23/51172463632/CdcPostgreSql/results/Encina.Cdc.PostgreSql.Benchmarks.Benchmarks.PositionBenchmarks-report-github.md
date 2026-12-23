```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.869 ns | 0.7340 ns | 0.0402 ns |  0.47 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.954 ns | 2.0672 ns | 0.1133 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.043 ns | 2.3656 ns | 0.1297 ns |  1.28 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 4.782 ns | 1.4063 ns | 0.0771 ns |  1.21 |    0.03 | 0.0019 |      32 B |        1.33 |
