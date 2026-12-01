```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.811 ns |  0.4725 ns | 0.0259 ns |  1.00 |    0.00 | 0.0010 |      24 B |        1.00 |
| FromBytes      | 52.329 ns | 38.8774 ns | 2.1310 ns |  6.70 |    0.24 | 0.0121 |     304 B |       12.67 |
| ToBytes        | 46.098 ns |  8.2689 ns | 0.4532 ns |  5.90 |    0.05 | 0.0060 |     152 B |        6.33 |
