```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.502 ns | 0.2346 ns | 0.0129 ns |  0.46 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.390 ns | 1.7092 ns | 0.0937 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.755 ns | 0.9794 ns | 0.0537 ns |  1.25 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.494 ns | 1.3273 ns | 0.0728 ns |  1.21 |    0.02 | 0.0019 |      32 B |        1.33 |
