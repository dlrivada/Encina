```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 140.665 ns |  8.2641 ns | 0.4530 ns | 18.98 |    0.05 | 0.0010 |      96 B |        4.00 |
| CreatePosition   |   7.412 ns |  0.1128 ns | 0.0062 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 601.337 ns | 68.7155 ns | 3.7665 ns | 81.13 |    0.44 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 535.794 ns | 21.8755 ns | 1.1991 ns | 72.29 |    0.15 | 0.0114 |    1008 B |       42.00 |
