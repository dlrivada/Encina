```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 102.042 ns |  5.3973 ns | 0.2958 ns | 16.64 |    0.05 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   6.131 ns |  0.1735 ns | 0.0095 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 467.026 ns | 11.9831 ns | 0.6568 ns | 76.18 |    0.14 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 419.128 ns | 17.6391 ns | 0.9669 ns | 68.37 |    0.16 | 0.0119 |    1008 B |       42.00 |
