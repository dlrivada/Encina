```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 160.171 ns |  8.2952 ns | 0.4547 ns | 19.79 |    0.05 | 0.0010 |      96 B |        4.00 |
| CreatePosition   |   8.094 ns |  0.1828 ns | 0.0100 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 614.902 ns | 13.3778 ns | 0.7333 ns | 75.97 |    0.11 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 564.539 ns | 51.5645 ns | 2.8264 ns | 69.75 |    0.31 | 0.0114 |    1008 B |       42.00 |
