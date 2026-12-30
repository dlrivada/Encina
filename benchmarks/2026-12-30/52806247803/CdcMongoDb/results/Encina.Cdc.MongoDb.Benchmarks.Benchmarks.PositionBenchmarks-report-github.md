```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 130.956 ns |  36.4611 ns |  1.9986 ns | 16.11 |    0.22 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   8.127 ns |   0.3638 ns |  0.0199 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 576.610 ns |  40.6217 ns |  2.2266 ns | 70.95 |    0.28 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 554.012 ns | 204.1408 ns | 11.1896 ns | 68.17 |    1.20 | 0.0601 |    1008 B |       42.00 |
