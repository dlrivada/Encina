```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 119.711 ns |  6.6395 ns | 0.3639 ns | 16.62 |    0.11 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.203 ns |  0.9143 ns | 0.0501 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 614.376 ns | 51.1351 ns | 2.8029 ns | 85.29 |    0.62 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 546.995 ns | 84.2150 ns | 4.6161 ns | 75.94 |    0.72 | 0.0601 |    1008 B |       42.00 |
