```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.28 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  99.761 ns |  10.5169 ns |  0.5765 ns | 18.58 |    0.18 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   5.370 ns |   0.9698 ns |  0.0532 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 463.769 ns | 457.6577 ns | 25.0858 ns | 86.37 |    4.11 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 400.338 ns |  62.3066 ns |  3.4152 ns | 74.56 |    0.84 | 0.0119 |    1008 B |       42.00 |
