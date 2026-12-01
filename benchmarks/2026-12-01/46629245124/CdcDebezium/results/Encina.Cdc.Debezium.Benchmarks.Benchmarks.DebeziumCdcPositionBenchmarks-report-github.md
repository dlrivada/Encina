```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.448 ns |  0.3160 ns | 0.0173 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 41.218 ns | 15.1497 ns | 0.8304 ns |  6.39 |    0.11 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 31.535 ns | 10.4928 ns | 0.5751 ns |  4.89 |    0.08 | 0.0091 |     152 B |        6.33 |
