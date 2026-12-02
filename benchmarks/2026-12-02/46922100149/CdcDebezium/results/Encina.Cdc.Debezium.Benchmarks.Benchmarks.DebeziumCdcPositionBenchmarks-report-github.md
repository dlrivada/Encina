```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.912 ns |  0.0429 ns | 0.0024 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 46.435 ns | 10.7567 ns | 0.5896 ns |  6.72 |    0.07 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 39.358 ns |  3.4248 ns | 0.1877 ns |  5.69 |    0.02 | 0.0091 |     152 B |        6.33 |
