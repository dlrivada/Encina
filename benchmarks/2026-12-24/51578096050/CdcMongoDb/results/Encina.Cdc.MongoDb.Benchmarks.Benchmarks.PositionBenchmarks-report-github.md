```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 128.399 ns | 11.352 ns | 0.6223 ns | 18.66 |    0.27 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.881 ns |  2.010 ns | 0.1102 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 444.931 ns | 59.063 ns | 3.2374 ns | 64.67 |    0.98 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 394.713 ns | 62.700 ns | 3.4368 ns | 57.38 |    0.90 | 0.0601 |    1008 B |       42.00 |
