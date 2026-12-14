```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 122.822 ns |  77.572 ns | 4.2520 ns | 17.23 |    0.63 | 0.0010 |      96 B |        4.00 |
| CreatePosition   |   7.131 ns |   3.036 ns | 0.1664 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 527.203 ns | 108.531 ns | 5.9489 ns | 73.96 |    1.68 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 485.325 ns |  46.770 ns | 2.5636 ns | 68.09 |    1.43 | 0.0114 |    1008 B |       42.00 |
