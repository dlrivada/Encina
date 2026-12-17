```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 102.841 ns | 43.0542 ns | 2.3599 ns | 16.53 |    0.33 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.221 ns |  0.4086 ns | 0.0224 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 431.131 ns | 28.4361 ns | 1.5587 ns | 69.31 |    0.31 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 392.214 ns | 94.7512 ns | 5.1936 ns | 63.05 |    0.75 | 0.0601 |    1008 B |       42.00 |
