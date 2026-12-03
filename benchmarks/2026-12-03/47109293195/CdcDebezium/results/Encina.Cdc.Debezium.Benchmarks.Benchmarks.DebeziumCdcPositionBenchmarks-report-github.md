```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.881 ns | 0.9454 ns | 0.0518 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 46.085 ns | 6.3507 ns | 0.3481 ns |  6.70 |    0.06 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 39.788 ns | 3.8284 ns | 0.2098 ns |  5.78 |    0.05 | 0.0091 |     152 B |        6.33 |
