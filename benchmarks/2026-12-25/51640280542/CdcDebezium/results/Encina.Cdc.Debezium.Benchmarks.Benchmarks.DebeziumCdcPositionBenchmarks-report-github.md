```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.706 ns |  2.124 ns | 0.1164 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 45.584 ns | 32.464 ns | 1.7795 ns |  6.80 |    0.25 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 37.757 ns | 23.090 ns | 1.2657 ns |  5.63 |    0.18 | 0.0018 |     152 B |        6.33 |
