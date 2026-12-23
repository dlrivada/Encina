```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 104.009 ns | 71.679 ns | 3.9290 ns | 14.70 |    0.52 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   7.077 ns |  1.929 ns | 0.1057 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 461.449 ns |  1.538 ns | 0.0843 ns | 65.22 |    0.85 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 444.192 ns | 37.342 ns | 2.0469 ns | 62.78 |    0.86 | 0.0119 |    1008 B |       42.00 |
