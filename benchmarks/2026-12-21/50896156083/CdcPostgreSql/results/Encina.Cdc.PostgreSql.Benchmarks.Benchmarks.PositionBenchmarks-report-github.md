```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.492 ns | 0.0256 ns | 0.0014 ns |  0.48 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.174 ns | 2.9863 ns | 0.1637 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.306 ns | 4.2060 ns | 0.2305 ns |  1.22 |    0.05 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.457 ns | 1.3595 ns | 0.0745 ns |  1.25 |    0.04 | 0.0019 |      32 B |        1.33 |
