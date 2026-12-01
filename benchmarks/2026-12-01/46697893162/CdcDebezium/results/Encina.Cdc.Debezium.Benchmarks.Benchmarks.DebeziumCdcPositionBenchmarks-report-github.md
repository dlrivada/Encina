```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.516 ns |  3.601 ns | 0.1974 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 43.616 ns | 23.095 ns | 1.2659 ns |  5.81 |    0.20 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 39.351 ns |  1.963 ns | 0.1076 ns |  5.24 |    0.12 | 0.0018 |     152 B |        6.33 |
