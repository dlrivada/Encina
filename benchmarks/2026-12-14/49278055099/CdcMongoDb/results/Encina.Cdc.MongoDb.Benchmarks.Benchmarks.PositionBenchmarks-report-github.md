```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 109.816 ns | 11.255 ns | 0.6169 ns | 17.51 |    0.33 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.273 ns |  2.365 ns | 0.1297 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 442.099 ns | 87.346 ns | 4.7877 ns | 70.50 |    1.44 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 400.071 ns | 13.388 ns | 0.7339 ns | 63.80 |    1.16 | 0.0601 |    1008 B |       42.00 |
