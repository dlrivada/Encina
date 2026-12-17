```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 100.683 ns | 19.9255 ns | 1.0922 ns | 16.76 |    0.16 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.009 ns |  0.2473 ns | 0.0136 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 445.168 ns | 83.7983 ns | 4.5933 ns | 74.08 |    0.68 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 395.795 ns | 52.7653 ns | 2.8922 ns | 65.87 |    0.44 | 0.0601 |    1008 B |       42.00 |
