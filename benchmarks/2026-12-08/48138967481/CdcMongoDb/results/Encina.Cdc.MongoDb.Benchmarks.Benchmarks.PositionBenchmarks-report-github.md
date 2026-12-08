```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 104.832 ns |   6.6646 ns |  0.3653 ns | 15.26 |    0.05 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   6.871 ns |   0.0834 ns |  0.0046 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 454.074 ns | 183.1521 ns | 10.0392 ns | 66.09 |    1.27 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 437.961 ns |  43.3418 ns |  2.3757 ns | 63.74 |    0.30 | 0.0119 |    1008 B |       42.00 |
