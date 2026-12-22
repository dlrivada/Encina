```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 116.439 ns |  2.189 ns | 0.1200 ns | 21.55 |    0.37 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   5.404 ns |  1.949 ns | 0.1068 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 457.611 ns | 11.566 ns | 0.6339 ns | 84.69 |    1.44 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 439.185 ns | 66.372 ns | 3.6381 ns | 81.28 |    1.49 | 0.0119 |    1008 B |       42.00 |
