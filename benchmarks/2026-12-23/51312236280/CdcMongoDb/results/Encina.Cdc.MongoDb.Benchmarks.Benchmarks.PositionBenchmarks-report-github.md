```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 100.840 ns |  16.246 ns |  0.8905 ns | 16.29 |    0.26 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   6.189 ns |   1.778 ns |  0.0975 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 504.021 ns |  94.233 ns |  5.1652 ns | 81.45 |    1.33 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 435.326 ns | 245.760 ns | 13.4709 ns | 70.35 |    2.12 | 0.0119 |    1008 B |       42.00 |
