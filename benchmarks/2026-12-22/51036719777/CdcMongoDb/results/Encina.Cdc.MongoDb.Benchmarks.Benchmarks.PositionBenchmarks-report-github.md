```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 100.683 ns |  3.631 ns | 0.1990 ns | 15.30 |    0.45 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   6.585 ns |  4.154 ns | 0.2277 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 464.040 ns | 63.340 ns | 3.4719 ns | 70.52 |    2.14 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 438.020 ns | 22.636 ns | 1.2407 ns | 66.57 |    1.98 | 0.0119 |    1008 B |       42.00 |
